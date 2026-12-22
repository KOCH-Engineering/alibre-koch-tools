Option Strict Off
' KOCH Engineering - update check for the Alibre add-ons (shared by all KOCH add-ons, one copy per add-on)
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License
'
' At most once a day (or when the user clicks "Check for updates" in About) the add-on asks GitHub for
' the latest release of its own repository. If it is newer, a window shows what's new and offers to update:
' the installer is downloaded from the release, its SHA-256 is checked against GitHub's digest, and it runs
' silently (with one Windows permission prompt). If only the add-on's core changed, it is installed at once
' while Alibre runs and the add-on reloads itself; if the loader changed (Alibre has it open), it is
' installed as soon as Alibre Design is closed.

Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Net
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Web.Script.Serialization
Imports System.Windows.Forms

Namespace KochTools

    Public NotInheritable Class Updater
        Private Sub New()
        End Sub

        Public Const Owner As String = "KOCH-Engineering"
        Public Shared Property Product As String = ""            ' "Send to Slicer"
        Public Shared Property Repo As String = ""               ' "alibre-send-to-slicer"
        Public Shared Property InstallerPrefix As String = ""    ' "KOCH-Send-to-Slicer-Setup-"
        Public Shared Property Current As String = "0.0.0"
        Public Shared Property IconFile As String = ""           ' the add-on's .ico, shown in the update window
        Private Shared _log As Action(Of String) = Sub(s As String)
                                                   End Sub
        Private Shared _invoker As Control
        Private Shared _busy As Boolean
        ''' <summary>From the loader (3.0 and newer): reloads the core. Nothing = an older loader, updates wait for Alibre to close.</summary>
        Friend Shared ReloadCore As Action
        ''' <summary>Set by Prepare when the update was installed at once (Alibre running).</summary>
        Friend Shared InstalledNow As Boolean

        Public Class Release
            Public Version As Version
            Public Tag As String = ""
            Public Notes As String = ""
            Public PageUrl As String = ""
            Public AssetName As String = ""
            Public AssetUrl As String = ""
            Public Sha256 As String = ""          ' lower-case hex, "" if GitHub gave none
        End Class

        ' ---------------------------------------------------------------- start

        ''' <summary>Called by the plug-in at start: checks once a day, after a delay, when an Alibre window is active.</summary>
        Public Shared Sub Start(product As String, repo As String, installerPrefix As String, current As String,
                                log As Action(Of String), delayMs As Integer, Optional iconFile As String = "",
                                Optional reload As Action = Nothing)
            Updater.IconFile = iconFile
            Updater.ReloadCore = reload
            Updater.Product = product
            Updater.Repo = repo
            Updater.InstallerPrefix = installerPrefix
            Updater.Current = current
            If log IsNot Nothing Then _log = log
            CleanOldDownloads()
            Try
                _invoker = New Control()
                _invoker.CreateControl()
                Dim h = _invoker.Handle
            Catch
                Return
            End Try
            If Not AutoCheck Then Return
            If LastCheck.Date = DateTime.Today Then Return
            Dim t As New System.Windows.Forms.Timer With {.Interval = Math.Max(1000, delayMs)}
            AddHandler t.Tick, Sub()
                                   t.Stop()
                                   t.Dispose()
                                   CheckInBackground(False, Nothing)
                               End Sub
            t.Start()
        End Sub

        ' installers from earlier updates (an update in progress waits for Alibre to close, so a day is plenty)
        Private Shared Sub CleanOldDownloads()
            Try
                Dim dir = Path.Combine(Path.GetTempPath(), "KOCH-Updates", Repo)
                If Not Directory.Exists(dir) Then Return
                For Each f In Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
                    Try
                        If File.GetLastWriteTime(f) < DateTime.Now.AddDays(-1) Then File.Delete(f)
                    Catch
                    End Try
                Next
                For Each d In Directory.GetDirectories(dir)
                    Try
                        If Not Directory.EnumerateFileSystemEntries(d).Any() Then Directory.Delete(d)
                    Catch
                    End Try
                Next
            Catch
            End Try
        End Sub

        ''' <summary>"Check for updates" in About: always checks and tells the result.</summary>
        Public Shared Sub CheckNow(owner As IWin32Window)
            CheckInBackground(True, owner)
        End Sub

        Private Shared Sub CheckInBackground(manual As Boolean, owner As IWin32Window)
            If _busy Then Return
            _busy = True
            Dim th As New Thread(Sub()
                                     Dim rel As Release = Nothing
                                     Dim err As String = ""
                                     Try
                                         rel = Latest()
                                     Catch ex As Exception
                                         err = ex.Message
                                     End Try
                                     Try
                                         _invoker.BeginInvoke(New MethodInvoker(Sub() AfterCheck(rel, err, manual, owner)))
                                     Catch
                                         _busy = False
                                     End Try
                                 End Sub) With {.IsBackground = True}
            th.Start()
        End Sub

        Private Shared Sub AfterCheck(rel As Release, err As String, manual As Boolean, owner As IWin32Window)
            _busy = False
            If err <> "" Then
                _log("Update check failed: " & err)
                If manual Then MessageBox.Show(owner, "Could not check for updates:" & vbCrLf & err, Product, MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            SaveState("lastcheck", DateTime.Today.ToString("yyyy-MM-dd"))
            Dim cur = ParseVersion(Current)
            If rel Is Nothing OrElse rel.Version Is Nothing OrElse rel.Version <= cur Then
                _log("Update check: " & Current & " is the newest")
                If manual Then MessageBox.Show(owner, "You have the newest version (" & Current & ").", Product, MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            _log("Update check: " & rel.Tag & " is available (installed " & Current & ")")
            If Not manual AndAlso LoadState("skip") = rel.Version.ToString(3) Then Return
            ShowWhenAlibreIsActive(rel, owner)
        End Sub

        ' an automatic check waits until the user is in an Alibre window, so the window is not lost behind others
        Private Shared Sub ShowWhenAlibreIsActive(rel As Release, owner As IWin32Window)
            Dim f = If(owner, CType(Form.ActiveForm, IWin32Window))
            If f Is Nothing Then
                Dim t As New System.Windows.Forms.Timer With {.Interval = 10000}
                AddHandler t.Tick, Sub()
                                       If Form.ActiveForm Is Nothing Then Return
                                       t.Stop()
                                       t.Dispose()
                                       ShowWhenAlibreIsActive(rel, Form.ActiveForm)
                                   End Sub
                t.Start()
                Return
            End If
            Using dlg As New UpdateForm(rel)
                dlg.ShowDialog(f)
            End Using
        End Sub

        ' ---------------------------------------------------------------- GitHub

        Private Shared Function Latest() As Release
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or SecurityProtocolType.Tls12
            Dim req = CType(WebRequest.Create("https://api.github.com/repos/" & Owner & "/" & Repo & "/releases/latest"), HttpWebRequest)
            req.UserAgent = "KOCH-" & Repo & "/" & Current
            req.Accept = "application/vnd.github+json"
            req.Timeout = 15000
            Dim json As String
            Using resp = req.GetResponse(), rd As New StreamReader(resp.GetResponseStream(), Encoding.UTF8)
                json = rd.ReadToEnd()
            End Using
            Dim ser As New JavaScriptSerializer() With {.MaxJsonLength = Integer.MaxValue}
            Dim d = CType(ser.DeserializeObject(json), Dictionary(Of String, Object))
            Dim rel As New Release With {
                .Tag = CStr(If(Get_(d, "tag_name"), "")),
                .Notes = CStr(If(Get_(d, "body"), "")),
                .PageUrl = CStr(If(Get_(d, "html_url"), ""))}
            rel.Version = ParseVersion(rel.Tag)
            ' installer: the .exe if attached, else the .zip that contains it
            Dim assets = TryCast(Get_(d, "assets"), Object())
            If assets IsNot Nothing Then
                For Each want In {".exe", ".zip"}
                    For Each a In assets
                        Dim ad = TryCast(a, Dictionary(Of String, Object))
                        If ad Is Nothing Then Continue For
                        Dim n = CStr(If(Get_(ad, "name"), ""))
                        If n.StartsWith(InstallerPrefix, StringComparison.OrdinalIgnoreCase) AndAlso n.EndsWith(want, StringComparison.OrdinalIgnoreCase) Then
                            rel.AssetName = n
                            rel.AssetUrl = CStr(If(Get_(ad, "browser_download_url"), ""))
                            Dim dg = CStr(If(Get_(ad, "digest"), ""))
                            If dg.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) Then rel.Sha256 = dg.Substring(7).ToLowerInvariant()
                            Exit For
                        End If
                    Next
                    If rel.AssetUrl <> "" Then Exit For
                Next
            End If
            Return rel
        End Function

        Private Shared Function Get_(d As Dictionary(Of String, Object), key As String) As Object
            Dim v As Object = Nothing
            If d IsNot Nothing AndAlso d.TryGetValue(key, v) Then Return v
            Return Nothing
        End Function

        Public Shared Function ParseVersion(s As String) As Version
            Dim m = Regex.Match(If(s, ""), "(\d+)\.(\d+)(?:\.(\d+))?")
            If Not m.Success Then Return New Version(0, 0, 0)
            Return New Version(CInt(m.Groups(1).Value), CInt(m.Groups(2).Value), If(m.Groups(3).Success, CInt(m.Groups(3).Value), 0))
        End Function

        ' ---------------------------------------------------------------- download and install

        ''' <summary>Downloads and checks the installer, then lets it run silently when Alibre closes. Returns "" or an error.</summary>
        Friend Shared Function Prepare(rel As Release) As String
            If rel.AssetUrl = "" Then Return "The release has no installer to download."
            Dim dir = Path.Combine(Path.GetTempPath(), "KOCH-Updates", Repo)
            Directory.CreateDirectory(dir)
            Dim file = Path.Combine(dir, rel.AssetName)
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or SecurityProtocolType.Tls12
            Using wc As New WebClient()
                wc.Headers.Add("User-Agent", "KOCH-" & Repo & "/" & Current)
                wc.DownloadFile(rel.AssetUrl, file)
            End Using
            If rel.Sha256 <> "" Then
                Dim got As String
                Using sha = SHA256.Create(), fs = IO.File.OpenRead(file)
                    got = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant()
                End Using
                If got <> rel.Sha256 Then
                    Try
                        IO.File.Delete(file)
                    Catch
                    End Try
                    Return "The download does not match the checksum on GitHub. Nothing was installed."
                End If
            End If
            Dim exe = file
            If file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) Then
                Dim outDir = Path.Combine(dir, Path.GetFileNameWithoutExtension(file))
                If Directory.Exists(outDir) Then Directory.Delete(outDir, True)
                ZipFile.ExtractToDirectory(file, outDir)
                exe = Directory.GetFiles(outDir, "*.exe", SearchOption.AllDirectories).FirstOrDefault()
                If exe Is Nothing Then Return "The downloaded zip contains no installer."
            End If
            ' Windows shows the file name in its permission prompt (the installer is not code-signed),
            ' so give it a name that says who it is from
            Try
                Dim named = Path.Combine(dir, "KOCH Engineering - " & Product & " update " & rel.Version.ToString(3) & ".exe")
                If Not String.Equals(named, exe, StringComparison.OrdinalIgnoreCase) Then
                    IO.File.Copy(exe, named, True)
                    exe = named
                End If
            Catch
            End Try
            ' the hash of the exact file that will run - checked again just before it starts
            Dim runHash As String
            Using sha2 = SHA256.Create(), fs2 = IO.File.OpenRead(exe)
                runHash = BitConverter.ToString(sha2.ComputeHash(fs2)).Replace("-", "")
            End Using
            ' Loader 3.0 and newer: install at once. The installer checks that its loader is the installed one
            ' (Alibre has that file open); if not, it exits with code 3 and changes nothing.
            InstalledNow = False
            If ReloadCore IsNot Nothing Then
                Dim nowHash As String
                Using sha3 = SHA256.Create(), fs3 = IO.File.OpenRead(exe)
                    nowHash = BitConverter.ToString(sha3.ComputeHash(fs3)).Replace("-", "")
                End Using
                If nowHash <> runHash Then Return "The downloaded installer was changed after it was checked, so it was not run."
                Dim p As Process
                Try
                    p = Process.Start(New ProcessStartInfo(exe, "/S /HOT") With {.UseShellExecute = True, .Verb = "runas"})
                Catch ex As System.ComponentModel.Win32Exception
                    Return "Windows did not get permission to run the installer."
                End Try
                p.WaitForExit()
                If p.ExitCode = 0 Then
                    InstalledNow = True
                    _log("Update " & rel.Tag & " installed while Alibre runs")
                    Return ""
                End If
                If p.ExitCode <> 3 Then Return "The installer stopped with code " & p.ExitCode & ". You can run it yourself: " & exe
                _log("Update " & rel.Tag & ": the loader changed, so it installs when Alibre closes")
            End If
            ' a small script waits for Alibre to close, runs the installer silently and says how it went
            Dim ps1 = Path.Combine(dir, "install-when-alibre-closes.ps1")
            Dim q = Function(s As String) "'" & s.Replace("'", "''") & "'"
            Dim title = "KOCH Engineering - " & Product
            Dim sb As New StringBuilder()
            sb.AppendLine("Add-Type -AssemblyName System.Windows.Forms")
            sb.AppendLine("try { Wait-Process -Id " & Process.GetCurrentProcess().Id & " -ErrorAction SilentlyContinue } catch {}")
            sb.AppendLine("Start-Sleep -Seconds 2")
            sb.AppendLine("if ((Get-FileHash -Algorithm SHA256 -LiteralPath " & q(exe) & ").Hash -ne " & q(runHash) & ") {")
            sb.AppendLine("  [System.Windows.Forms.MessageBox]::Show(" & q("KOCH Engineering – " & Product & ": the downloaded installer was changed after it was checked, so it was not run.") & ", " & q(title) & ") | Out-Null")
            sb.AppendLine("  exit 1")
            sb.AppendLine("}")
            sb.AppendLine("try {")
            sb.AppendLine("  $p = Start-Process -FilePath " & q(exe) & " -ArgumentList '/S' -Verb RunAs -Wait -PassThru")
            sb.AppendLine("  if ($p.ExitCode -eq 0) { [System.Windows.Forms.MessageBox]::Show(" & q("KOCH Engineering – " & Product & " (add-on for Alibre Design) was updated to " & rel.Version.ToString(3) & "." & vbCrLf & vbCrLf & "It is ready the next time you start Alibre Design.") & ", " & q(title) & ") | Out-Null }")
            sb.AppendLine("  else { [System.Windows.Forms.MessageBox]::Show(" & q("KOCH Engineering – " & Product & ": the update did not finish (code ") & " + $p.ExitCode + " & q("). You can run the installer yourself:" & vbCrLf & exe) & ", " & q(title) & ") | Out-Null }")
            sb.AppendLine("} catch {")
            sb.AppendLine("  [System.Windows.Forms.MessageBox]::Show(" & q("KOCH Engineering – " & Product & ": the update was not installed. You can run the installer yourself:" & vbCrLf & exe) & ", " & q(title) & ") | Out-Null")
            sb.AppendLine("}")
            IO.File.WriteAllText(ps1, sb.ToString(), New UTF8Encoding(True))
            Dim psi As New ProcessStartInfo("powershell.exe",
                "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File """ & ps1 & """") With {
                .UseShellExecute = False, .CreateNoWindow = True}
            Process.Start(psi)
            _log("Update " & rel.Tag & " downloaded (" & rel.AssetName & "); installs when Alibre closes")
            Return ""
        End Function

        ' ---------------------------------------------------------------- state (per add-on)

        Private Shared ReadOnly Property StateFile As String
            Get
                Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                    "KOCH Engineering", "updates-" & Repo & ".ini")
            End Get
        End Property

        Private Shared Function LoadState(key As String) As String
            Try
                If Not File.Exists(StateFile) Then Return ""
                For Each l In File.ReadAllLines(StateFile)
                    Dim i = l.IndexOf("="c)
                    If i > 0 AndAlso l.Substring(0, i).Trim() = key Then Return l.Substring(i + 1).Trim()
                Next
            Catch
            End Try
            Return ""
        End Function

        Friend Shared Sub SaveState(key As String, value As String)
            Try
                Dim d As New Dictionary(Of String, String)
                If File.Exists(StateFile) Then
                    For Each l In File.ReadAllLines(StateFile)
                        Dim i = l.IndexOf("="c)
                        If i > 0 Then d(l.Substring(0, i).Trim()) = l.Substring(i + 1).Trim()
                    Next
                End If
                d(key) = value
                Directory.CreateDirectory(Path.GetDirectoryName(StateFile))
                File.WriteAllLines(StateFile, d.Select(Function(kv) kv.Key & "=" & kv.Value))
            Catch
            End Try
        End Sub

        Friend Shared Property AutoCheck As Boolean
            Get
                Return LoadState("auto") <> "0"
            End Get
            Set(v As Boolean)
                SaveState("auto", If(v, "1", "0"))
            End Set
        End Property

        Private Shared ReadOnly Property LastCheck As DateTime
            Get
                Dim d As DateTime
                If DateTime.TryParse(LoadState("lastcheck"), d) Then Return d
                Return DateTime.MinValue
            End Get
        End Property

        Friend Shared Sub Skip(v As Version)
            SaveState("skip", v.ToString(3))
        End Sub

        ' release notes without the markdown noise (images, ** **, links)
        Friend Shared Function PlainNotes(md As String) As String
            Dim lines As New List(Of String)
            For Each raw In If(md, "").Replace(vbCr, "").Split(ChrW(10))
                Dim l = raw.TrimEnd()
                If Regex.IsMatch(l, "^\s*!\[") OrElse l.TrimStart().StartsWith("<img", StringComparison.OrdinalIgnoreCase) Then Continue For
                l = Regex.Replace(l, "\[([^\]]+)\]\([^)]+\)", "$1")
                l = l.Replace("**", "").Replace("__", "").Replace("`", "")
                l = Regex.Replace(l, "^\s*#+\s*", "")
                l = Regex.Replace(l, "^(\s*)[-*] ", "$1• ")
                If l = "" AndAlso (lines.Count = 0 OrElse lines(lines.Count - 1) = "") Then Continue For
                lines.Add(l)
            Next
            Return String.Join(vbCrLf, lines).Trim()
        End Function
    End Class

    ' ---------------------------------------------------------------- the window

    Friend Class UpdateForm
        Inherits Form

        Private ReadOnly _rel As Updater.Release
        Private ReadOnly _status As Label
        Private ReadOnly _update As Button
        Private ReadOnly _later As Button
        Private ReadOnly _skip As Button
        Private ReadOnly _auto As CheckBox

        Public Sub New(rel As Updater.Release)
            _rel = rel
            Text = "KOCH Engineering – " & Updater.Product & " update"
            FormBorderStyle = FormBorderStyle.FixedDialog
            MaximizeBox = False : MinimizeBox = False : ShowInTaskbar = False
            StartPosition = FormStartPosition.CenterParent
            Font = New Font("Segoe UI", 9.0F)
            BackColor = Color.White
            ClientSize = New Size(500, 380)

            ' the add-on's icon, name and who it is from
            Dim tx = 18
            Try
                If Updater.IconFile <> "" AndAlso File.Exists(Updater.IconFile) Then
                    Using i As New Icon(Updater.IconFile, 48, 48)
                        Controls.Add(New PictureBox With {.Image = i.ToBitmap(), .SizeMode = PictureBoxSizeMode.Zoom,
                                                          .Size = New Size(48, 48), .Location = New Point(18, 14)})
                    End Using
                    tx = 76
                End If
            Catch
            End Try
            Controls.Add(New Label With {.Text = Updater.Product & " " & rel.Version.ToString(3) & " is available",
                                         .Font = New Font("Segoe UI", 13.0F, FontStyle.Bold), .AutoSize = True, .Location = New Point(tx, 12)})
            Controls.Add(New Label With {.Text = "KOCH Engineering · add-on for Alibre Design", .ForeColor = Color.FromArgb(&H18, &H5F, &HA5),
                                         .AutoSize = True, .Location = New Point(tx + 2, 40)})
            Controls.Add(New Label With {.Text = "You have version " & Updater.Current & ". What's new:", .ForeColor = Color.DimGray,
                                         .AutoSize = True, .Location = New Point(20, 72)})
            Dim notes As New TextBox With {.Multiline = True, .ReadOnly = True, .ScrollBars = ScrollBars.Vertical,
                                           .BackColor = Color.FromArgb(&HF6, &HF7, &HF9), .BorderStyle = BorderStyle.FixedSingle,
                                           .Location = New Point(20, 94), .Size = New Size(460, 168), .TabStop = False,
                                           .Text = Updater.PlainNotes(rel.Notes)}
            Controls.Add(notes)
            Dim page As New LinkLabel With {.Text = "Release page on GitHub", .AutoSize = True, .Location = New Point(18, 268),
                                            .LinkBehavior = LinkBehavior.HoverUnderline}
            AddHandler page.LinkClicked, Sub()
                                             Try
                                                 Process.Start(New ProcessStartInfo(_rel.PageUrl) With {.UseShellExecute = True})
                                             Catch
                                             End Try
                                         End Sub
            Controls.Add(page)
            _auto = New CheckBox With {.Text = "Check for updates automatically", .AutoSize = True, .Location = New Point(300, 267),
                                       .Checked = Updater.AutoCheck}
            AddHandler _auto.CheckedChanged, Sub() Updater.AutoCheck = _auto.Checked
            Controls.Add(_auto)
            _status = New Label With {.AutoSize = False, .Location = New Point(20, 294), .Size = New Size(460, 34), .ForeColor = Color.FromArgb(&H18, &H5F, &HA5),
                                      .Text = If(Updater.ReloadCore IsNot Nothing,
                                                "The update is installed right away, without closing Alibre Design. Windows asks for permission once.",
                                                "The update is installed when you close Alibre Design. Windows asks for permission once.")}
            Controls.Add(_status)

            _update = New Button With {.Text = "Update", .Size = New Size(150, 32), .Location = New Point(20, 334),
                                       .FlatStyle = FlatStyle.Flat, .BackColor = Color.FromArgb(&H19, &H19, &H19), .ForeColor = Color.White}
            _update.FlatAppearance.BorderSize = 0
            AddHandler _update.Click, AddressOf OnUpdate
            _later = New Button With {.Text = "Later", .Size = New Size(100, 32), .Location = New Point(260, 334), .FlatStyle = FlatStyle.Flat}
            _later.FlatAppearance.BorderColor = Color.Silver
            AddHandler _later.Click, Sub() Close()
            _skip = New Button With {.Text = "Skip this version", .Size = New Size(120, 32), .Location = New Point(366, 334), .FlatStyle = FlatStyle.Flat}
            _skip.FlatAppearance.BorderColor = Color.Silver
            AddHandler _skip.Click, Sub()
                                        Updater.Skip(_rel.Version)
                                        Close()
                                    End Sub
            Controls.AddRange({_update, _later, _skip})
            AcceptButton = _update
            CancelButton = _later
            ActiveControl = _update      ' not the notes box (its text would show selected)
            If rel.AssetUrl = "" Then
                _update.Enabled = False
                _status.Text = "This release has no installer attached - see the release page."
            End If
        End Sub

        Private Sub OnUpdate(sender As Object, e As EventArgs)
            _update.Enabled = False : _skip.Enabled = False
            _update.Text = "Downloading…"
            _update.BackColor = Color.FromArgb(&H55, &H55, &H55)
            _status.Text = "Downloading " & _rel.AssetName & " …"
            Dim th As New Thread(Sub()
                                     Dim err As String
                                     Try
                                         err = Updater.Prepare(_rel)
                                     Catch ex As Exception
                                         err = ex.Message
                                     End Try
                                     Try
                                         BeginInvoke(New MethodInvoker(Sub() Done(err)))
                                     Catch
                                     End Try
                                 End Sub) With {.IsBackground = True}
            th.Start()
        End Sub

        Private Sub Done(err As String)
            If err <> "" Then
                _status.ForeColor = Color.Firebrick
                _status.Text = "Update failed: " & err
                _update.Text = "Try again"
                _update.Enabled = True
                Return
            End If
            ' a clear "done" state instead of a greyed-out black button
            _update.Text = "✓  Ready"
            _update.BackColor = Color.FromArgb(&HE3, &HF4, &HE6)
            _update.ForeColor = Color.FromArgb(&H1E, &H6B, &H2E)
            _update.FlatAppearance.BorderSize = 1
            _update.FlatAppearance.BorderColor = Color.FromArgb(&H8C, &HC9, &H97)
            _update.Enabled = True
            RemoveHandler _update.Click, AddressOf OnUpdate
            AddHandler _update.Click, Sub() Close()
            _later.Text = "Close"
            _later.Focus()
            _skip.Visible = False
            If Updater.InstalledNow Then
                ' installed while Alibre runs: the add-on is reloaded when this window closes
                _status.Text = Updater.Product & " " & _rel.Version.ToString(3) & " is installed and ready – no need to restart Alibre Design."
                Dim reload = Updater.ReloadCore
                AddHandler FormClosed, Sub()
                                           Try
                                               ' after this window and the core's own code have returned
                                               Dim t As New System.Windows.Forms.Timer With {.Interval = 200}
                                               AddHandler t.Tick, Sub()
                                                                      t.Stop()
                                                                      t.Dispose()
                                                                      reload()
                                                                  End Sub
                                               t.Start()
                                           Catch
                                           End Try
                                       End Sub
            Else
                ' this update needs Alibre closed - say so clearly, or the user waits for it to happen by itself
                _status.ForeColor = Color.FromArgb(&HB4, &H53, &H9)
                _status.Font = New Font(_status.Font, FontStyle.Bold)
                _status.Text = "Close Alibre Design to finish the update to " & _rel.Version.ToString(3) &
                               " – it installs as soon as Alibre has closed. Windows asks for permission once."
                _update.Text = "✓  Downloaded"
            End If
        End Sub
    End Class

End Namespace
