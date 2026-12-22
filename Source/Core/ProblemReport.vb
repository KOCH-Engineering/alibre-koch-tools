' KOCH add-ons - "Report a problem" (KOCH Engineering, Henrik J. Koch, Denmark) - common to all KOCH add-ons
'
' The user writes a note; the add-on packs its log and settings into a zip file in Documents\KOCH Engineering reports and,
' when the user clicks Send report, uploads it over HTTPS to KOCH Engineering's own web server (koch-engineering.com/report/,
' server/report/index.php in the 3Dconnexion Keys repo), which e-mails it on. Nothing is sent before that click. If the upload fails, the old
' way is offered: an e-mail to KOCH Engineering that the user attaches the zip to.
' By default file names and the Windows user name are replaced in the copies, so the report says less about
' the user's projects. The originals are not changed.
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Net
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Windows.Forms

Namespace KochTools

    Friend Class ProblemReport
        Inherits Form

        ' put together at run time, so the address does not appear as plain text in the source on GitHub
        Private Shared ReadOnly Property MailTo As String
            Get
                Return String.Concat("mail", ChrW(64), "koch-engineering", ".", "com")
            End Get
        End Property

        Private ReadOnly _product As String
        Private ReadOnly _version As String
        Private ReadOnly _files As String()
        Private ReadOnly _note As TextBox
        Private ReadOnly _hide As CheckBox
        Private ReadOnly _email As TextBox
        Private ReadOnly _send As Button

        Private Const ReportUrl As String = "https://koch-engineering.com/report/index.php"

        ''' <summary>Shows the report window. files: logs and settings to include (missing ones are skipped).</summary>
        Public Shared Sub ShowFor(owner As IWin32Window, product As String, version As String, files As IEnumerable(Of String))
            Using f As New ProblemReport(product, version, files.ToArray())
                f.ShowDialog(owner)
            End Using
        End Sub

        ''' <summary>One line in the add-on's own log (the addon.log among the report's files) - so a report that did not
        ''' arrive can be followed (2026-12-22: a report from Parallels on a Mac vanished without a trace).</summary>
        Private Sub LogLine(text As String)
            Try
                Dim lp = _files.FirstOrDefault(Function(f) String.Equals(Path.GetFileName(f), "addon.log", StringComparison.OrdinalIgnoreCase))
                If lp IsNot Nothing Then File.AppendAllText(lp, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Globalization.CultureInfo.InvariantCulture) & "  " & text & vbCrLf)
            Catch
            End Try
        End Sub

        Private Sub New(product As String, version As String, files As String())
            _product = product
            _version = version
            _files = files
            Text = "Report a problem - " & product
            Font = Ui.F(9.0F)
            FormBorderStyle = FormBorderStyle.FixedDialog
            MaximizeBox = False : MinimizeBox = False
            ShowInTaskbar = False
            StartPosition = FormStartPosition.CenterParent
            BackColor = Color.White
            ClientSize = New Size(Ui.Px(480), Ui.Px(380))

            Dim y = Ui.Px(16)
            Controls.Add(New Label With {.Text = "Report a problem", .Font = Ui.F(12.0F, FontStyle.Bold),
                                         .Location = New Point(Ui.Px(18), y), .AutoSize = True})
            y += Ui.Px(32)
            Controls.Add(New Label With {.Text = "What did you do, what did you expect, and what happened?",
                                         .Location = New Point(Ui.Px(18), y), .AutoSize = True})
            y += Ui.Px(22)
            _note = New TextBox With {.Multiline = True, .ScrollBars = ScrollBars.Vertical, .AcceptsReturn = True,
                                      .Location = New Point(Ui.Px(20), y), .Size = New Size(Ui.Px(440), Ui.Px(110))}
            Controls.Add(_note)
            y = _note.Bottom + 10
            _hide = New CheckBox With {.Text = "Hide file names and my Windows user name (recommended)", .Checked = True,
                                       .Location = New Point(Ui.Px(20), y), .AutoSize = True}
            Controls.Add(_hide)
            y = _hide.Bottom + 12
            Controls.Add(New Label With {.Text = "Your e-mail, if you would like an answer (optional):",
                                         .Location = New Point(Ui.Px(18), y), .AutoSize = True})
            y += Ui.Px(20)
            _email = New TextBox With {.Location = New Point(Ui.Px(20), y), .Width = Ui.Px(440)}
            Controls.Add(_email)
            y = _email.Bottom + 12
            Dim info As New Label With {
                .Text = "Send report sends a zip file with the add-on's log and settings over a secure connection to KOCH Engineering's " &
                        "own web server. Nothing is sent before you click it. The report is read only to find the problem and is " &
                        "deleted after 90 days. A copy is kept in Documents\KOCH Engineering reports.",
                .ForeColor = Color.DimGray, .Location = New Point(Ui.Px(20), y), .Size = New Size(Ui.Px(440), Ui.Px(66))}
            Controls.Add(info)
            y = info.Bottom + 12

            _send = New Button With {.Text = "Send report", .Size = New Size(Ui.Px(130), Ui.Px(30)), .Location = New Point(Ui.Px(220), y),
                                     .FlatStyle = FlatStyle.Flat, .BackColor = Color.FromArgb(&H18, &H5F, &HA5),
                                     .ForeColor = Color.White}
            _send.FlatAppearance.BorderSize = 0
            AddHandler _send.Click, AddressOf OnSend
            Dim cancel As New Button With {.Text = "Cancel", .Size = New Size(Ui.Px(100), Ui.Px(30)), .Location = New Point(Ui.Px(360), y),
                                           .DialogResult = DialogResult.Cancel}
            Controls.Add(_send) : Controls.Add(cancel)
            CancelButton = cancel
            ClientSize = New Size(ClientSize.Width, _send.Bottom + Ui.Px(16))
            ActiveControl = _note
            LogLine("Report step: window opened")
            AddHandler FormClosed, Sub()
                                       If Not _sent Then LogLine("Report step: window closed - " & If(_tried, "after trying to send", "nothing sent"))
                                   End Sub
        End Sub

        Private _sent As Boolean     ' sent to the server, or handed to the e-mail program
        Private _tried As Boolean

        Private Async Sub OnSend(sender As Object, e As EventArgs)
            Dim zipPath As String
            _tried = True
            LogLine("Report step: Send clicked")   ' before the zip is made, so this line is in the report too
            Try
                zipPath = Build()
                LogLine("Report step: report file made (" & (New FileInfo(zipPath).Length / 1024.0).ToString("0.0", Globalization.CultureInfo.InvariantCulture) & " KB) - " & zipPath)
            Catch ex As Exception
                LogLine("Report step: report file could not be made - " & ex.Message)
                MessageBox.Show(Me, "The report could not be created: " & ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End Try
            _send.Enabled = False
            _send.Text = "Sending..."
            UseWaitCursor = True
            Dim fields As New Dictionary(Of String, String) From {
                {"product", _product}, {"version", _version}, {"email", _email.Text.Trim()},
                {"note", _note.Text.Trim()}, {"alibre", AlibreName()}, {"windows", WindowsName()}}
            Dim result As String = Nothing, problem As String = Nothing
            Try
                result = Await Threading.Tasks.Task.Run(Function() ReportUpload.Upload(ReportUrl, zipPath, fields, AddressOf LogLine))
            Catch ex As Exception
                problem = ex.Message
                LogLine("Report step: sending failed - " & ex.GetType().Name & ": " & ex.Message)
            End Try
            UseWaitCursor = False
            Dim id = If(result Is Nothing, "", Regex.Match(result, """id""\s*:\s*""([0-9A-Za-z-]+)""").Groups(1).Value)
            If id <> "" AndAlso result.Contains("""ok"":true") Then
                _sent = True
                LogLine("Report sent: number " & id & ", e-mailed on by the server: " & If(result.Contains("""mailed"":true"), "yes", "no") & ", copy in " & zipPath)
                Hide()
                ' on top of Alibre - without an owner the box could open behind Alibre's window, unseen
                Using top As New Form With {.TopMost = True, .ShowInTaskbar = False, .StartPosition = FormStartPosition.CenterScreen,
                                            .Size = New Size(1, 1), .FormBorderStyle = FormBorderStyle.None, .Opacity = 0}
                    top.Show()
                    MessageBox.Show(top, "Thank you - your report has been sent to KOCH Engineering." & vbCrLf & vbCrLf &
                                    "Report number: " & id & vbCrLf & "A copy is in " & Path.GetDirectoryName(zipPath) & ".",
                                    "Report a problem - " & _product, MessageBoxButtons.OK, MessageBoxIcon.Information)
                End Using
                DialogResult = DialogResult.OK
                Close()
                Return
            End If
            If problem Is Nothing Then
                Dim m = Regex.Match(If(result, ""), """error""\s*:\s*""([^""]*)""")
                problem = If(m.Success, m.Groups(1).Value, "no answer from the server")
            End If
            LogLine("Report could not be sent (" & problem & "), copy in " & zipPath)
            ' could not send: the old way - an e-mail the user attaches the zip to
            MessageBox.Show(Me, "The report could not be sent (" & problem & ")." & vbCrLf & vbCrLf &
                                "It is saved - please e-mail it instead. Your e-mail program opens next.",
                            Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            MailIt(zipPath)
        End Sub

        Private Shared Function AlibreName() As String
            Try
                Dim fv = Process.GetCurrentProcess().MainModule.FileVersionInfo
                Return fv.ProductName & " " & fv.FileVersion
            Catch
                Return ""
            End Try
        End Function

        ' the old way, when sending fails: open an e-mail to KOCH Engineering and show where the zip is
        Private Sub MailIt(zipPath As String)
            Dim subject = "[" & _product & " " & _version & "] Problem report"
            Dim note = _note.Text.Trim()
            If note.Length > 1200 Then note = note.Substring(0, 1200) & " ..."
            Dim body = If(note = "", "(no description)", note) & vbCrLf & vbCrLf &
                       SystemInfo(False) & vbCrLf &
                       "Attached: " & Path.GetFileName(zipPath) & " (in Documents\KOCH Engineering reports)"
            Dim opened = False
            Try
                Process.Start(New ProcessStartInfo("mailto:" & MailTo & "?subject=" & Uri.EscapeDataString(subject) &
                                                   "&body=" & Uri.EscapeDataString(body)) With {.UseShellExecute = True})
                opened = True
                LogLine("Report step: e-mail program asked to open a new mail")
            Catch ex As Exception
                LogLine("Report step: no e-mail program could be opened - " & ex.Message)
            End Try
            _sent = opened
            Hide()                         ' only the result window is left on the screen
            ShowWhere(zipPath, opened)
            DialogResult = DialogResult.OK
            Close()
        End Sub

        ' The report's place, with its full path, on top of everything (the e-mail window may have opened over Alibre)
        Private Sub ShowWhere(zipPath As String, mailOpened As Boolean)
            LogLine("Report step: window showing where the copy is")
            If Not mailOpened Then
                Try
                    Clipboard.SetText(MailTo)
                Catch
                End Try
            End If
            Using f As New Form With {.Text = "Report a problem - " & _product, .FormBorderStyle = FormBorderStyle.FixedDialog,
                                      .MaximizeBox = False, .MinimizeBox = False, .ShowInTaskbar = False, .TopMost = True,
                                      .StartPosition = FormStartPosition.CenterScreen, .BackColor = Color.White,
                                      .Font = Ui.F(9.0F), .ClientSize = New Size(Ui.Px(520), Ui.Px(216))}
                f.Controls.Add(New Label With {.Text = "Your report is ready", .Font = Ui.F(12.0F, FontStyle.Bold),
                                               .Location = New Point(Ui.Px(18), Ui.Px(14)), .AutoSize = True})
                ' whether an e-mail really opened can't be known (mailto may go to a browser that does nothing) - so
                ' always show the address too
                f.Controls.Add(New Label With {
                    .Text = "Please send this file to " & MailTo & "." & vbCrLf &
                            If(mailOpened, "Your e-mail program should have opened a message for it – if not, write to the address yourself.",
                                           "No e-mail program opened – write to the address yourself (it is copied to the clipboard)."),
                    .Location = New Point(Ui.Px(20), Ui.Px(48)), .Size = New Size(Ui.Px(480), Ui.Px(36))})
                f.Controls.Add(New TextBox With {.Text = zipPath, .ReadOnly = True, .Location = New Point(Ui.Px(20), Ui.Px(88)), .Width = Ui.Px(480), .BackColor = Color.White})
                f.Controls.Add(New Label With {.Text = "Tip: drag the file from the folder window into the e-mail, or use Copy path in the e-mail's Attach dialog.",
                                               .ForeColor = Color.DimGray, .Location = New Point(Ui.Px(20), Ui.Px(118)), .AutoSize = True})
                Dim showIt As New Button With {.Text = "Show in folder", .Size = New Size(Ui.Px(120), Ui.Px(30)), .Location = New Point(Ui.Px(20), Ui.Px(166))}
                AddHandler showIt.Click, Sub()
                                             f.TopMost = False           ' let the folder window come in front
                                             ShowInFolder(zipPath)
                                         End Sub
                Dim copyIt As New Button With {.Text = "Copy path", .Size = New Size(Ui.Px(100), Ui.Px(30)), .Location = New Point(Ui.Px(148), Ui.Px(166))}
                AddHandler copyIt.Click, Sub()
                                             Try
                                                 Clipboard.SetText(zipPath)
                                             Catch
                                             End Try
                                         End Sub
                Dim copyMail As New Button With {.Text = "Copy address", .Size = New Size(Ui.Px(110), Ui.Px(30)), .Location = New Point(Ui.Px(256), Ui.Px(166))}
                AddHandler copyMail.Click, Sub()
                                               Try
                                                   Clipboard.SetText(MailTo)
                                               Catch
                                               End Try
                                           End Sub
                f.Controls.Add(copyMail)
                Dim ok As New Button With {.Text = "Done", .Size = New Size(Ui.Px(100), Ui.Px(30)), .Location = New Point(Ui.Px(400), Ui.Px(166)), .DialogResult = DialogResult.OK}
                f.Controls.Add(showIt) : f.Controls.Add(copyIt) : f.Controls.Add(ok)
                f.AcceptButton = ok : f.CancelButton = ok
                f.ShowDialog()
            End Using
        End Sub

        <Runtime.InteropServices.DllImport("shell32.dll", CharSet:=Runtime.InteropServices.CharSet.Unicode)>
        Private Shared Function ILCreateFromPath(path As String) As IntPtr
        End Function
        <Runtime.InteropServices.DllImport("shell32.dll")>
        Private Shared Sub ILFree(pidl As IntPtr)
        End Sub
        <Runtime.InteropServices.DllImport("shell32.dll")>
        Private Shared Function SHOpenFolderAndSelectItems(pidlFolder As IntPtr, cidl As UInteger, apidl As IntPtr, flags As UInteger) As Integer
        End Function
        <Runtime.InteropServices.DllImport("user32.dll")>
        Private Shared Function AllowSetForegroundWindow(processId As Integer) As Boolean
        End Function

        ' Opens the folder with the file selected, in front: Explorer runs in another process, which Windows
        ' otherwise may not let come to the front (it only flashed on the taskbar)
        Private Shared Sub ShowInFolder(file As String)
            Try
                AllowSetForegroundWindow(-1)
                Dim pidl = ILCreateFromPath(file)
                If pidl <> IntPtr.Zero Then
                    Try
                        If SHOpenFolderAndSelectItems(pidl, 0, IntPtr.Zero, 0) = 0 Then Return
                    Finally
                        ILFree(pidl)
                    End Try
                End If
            Catch
            End Try
            Try
                Process.Start("explorer.exe", "/select,""" & file & """")
            Catch
            End Try
        End Sub

        Private Function Build() As String
            ' a folder of its own, not the Desktop itself: "show in folder" on a Desktop file only selects its icon on
            ' the desktop, behind all windows
            Dim desk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "KOCH Engineering reports")
            Directory.CreateDirectory(desk)
            Dim zipPath = Path.Combine(desk, "KOCH " & _product & " report " & DateTime.Now.ToString("yyyy-MM-dd HHmm") & ".zip")
            If File.Exists(zipPath) Then File.Delete(zipPath)
            Dim names As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Using zip = ZipFile.Open(zipPath, ZipArchiveMode.Create)
                Add(zip, "report.txt", "Problem report - " & _product & vbCrLf & vbCrLf &
                                       "Description:" & vbCrLf & _note.Text.Trim() & vbCrLf & vbCrLf & SystemInfo(True))
                names.Add("report.txt")
                For Each f In _files.Where(Function(p) Not String.IsNullOrEmpty(p)).Distinct(StringComparer.OrdinalIgnoreCase)
                    Try
                        If Not File.Exists(f) Then Continue For
                        Dim n = Path.GetFileName(f)
                        Dim k = 2
                        While names.Contains(n)
                            n = Path.GetFileNameWithoutExtension(f) & "-" & k & Path.GetExtension(f)
                            k += 1
                        End While
                        names.Add(n)
                        Add(zip, n, ReadShared(f))
                    Catch
                    End Try
                Next
            End Using
            Return zipPath
        End Function

        Private Sub Add(zip As ZipArchive, name As String, content As String)
            If _hide.Checked Then content = Anonymize(content)
            Dim entry = zip.CreateEntry(name)
            Using w As New StreamWriter(entry.Open(), New UTF8Encoding(False))
                w.Write(content)
            End Using
        End Sub

        ' the log is open in Alibre - read it shared; very long files: the last 2 MB
        Private Shared Function ReadShared(p As String) As String
            Using fs As New FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                Const Max As Long = 2 * 1024 * 1024
                If fs.Length > Max Then fs.Seek(-Max, SeekOrigin.End)
                Using r As New StreamReader(fs, Encoding.UTF8, True)
                    Return r.ReadToEnd()
                End Using
            End Using
        End Function

        Private ReadOnly _fileNames As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

        Private Function FileAlias(name As String) As String
            If String.Equals(name, "Home", StringComparison.OrdinalIgnoreCase) Then Return name     ' Alibre's start window
            Dim a As String = Nothing
            If Not _fileNames.TryGetValue(name, a) Then
                a = "<file " & (_fileNames.Count + 1) & ">"
                _fileNames(name) = a
            End If
            Return a
        End Function

        Private Const Exts As String = "ad_prt|ad_asm|ad_drw|ad_smp|ad_pkg|ad_bom|stl|3mf|obj|amf|step|stp|iges|igs|sat|sab|x_t|dxf|dwg|pdf|gcode|bgcode"

        ' Where the KOCH add-ons write the name of a part, assembly or drawing in their logs. Each pattern's first group
        ' is a name; every name found is then replaced everywhere in the report (also inside folder paths).
        Private Shared ReadOnly NamePatterns As String() = {
            "(?<=['""])([^'""\r\n]+?)(?= - Alibre Design)",                                  ' window title: 'Bracket - Alibre Design Expert V29.1'
            "\b(?:Assembly|Part|Drawing|Sheet Metal|Weldment|Sketch) '([^'\r\n]+)'",          ' Assembly 'Bracket set': ...
            "(?m)^\d{4}-\d\d-\d\d \d\d:\d\d:\d\d {3,}(.+?) \(\d+x\)",                ' indented part list: "    Bracket (2x)"
            "Reading parts through AlibreX \(([^)\r\n]+)\)",
            "STL units: (.+?) (?:was written in|- part )",
            "STL units check of (.+?) failed",
            "Export of (.+?) failed",
            "Skipped \(suppressed/hidden\): ([^\r\n]+)"}

        ''' <summary>Replaces the Windows user and computer name, the names of parts, assemblies and drawings (in the
        ''' log lines above and in Alibre window titles) and file names of designs and exports. The same name always gets
        ''' the same alias.</summary>
        Private Function Anonymize(s As String) As String
            ' names of parts, assemblies and drawings, wherever the log mentions them
            Dim names As New HashSet(Of String)(StringComparer.Ordinal)
            For Each pat In NamePatterns
                For Each m As Match In Regex.Matches(s, pat)
                    For Each n In m.Groups(1).Value.Split({", "}, StringSplitOptions.RemoveEmptyEntries)
                        n = Regex.Replace(n.Trim(), "<\d+>$", "")                 ' "Bracket<1>" = instance 1 of Bracket
                        n = Regex.Replace(n, "\.(" & Exts & ")$", "", RegexOptions.IgnoreCase)
                        If n.Length >= 3 AndAlso Not n.StartsWith("<file ") Then names.Add(n)
                    Next
                Next
            Next
            For Each n In names.OrderByDescending(Function(x) x.Length)
                If String.Equals(n, "Home", StringComparison.OrdinalIgnoreCase) Then Continue For   ' Alibre's start window
                s = Regex.Replace(s, "(?<![\w-])" & Regex.Escape(n) & "(?![\w-])", FileAlias(n).Replace("$", "$$"))
            Next
            ' file names with a design or export extension, after a path separator, quote, '=' or the line start
            s = Regex.Replace(s, "(?im)(?<=[\\/'""=]|^|\t)[^\\/:*?""<>|\r\n'\t]+?\.(" & Exts & ")\b",
                              Function(m) FileAlias(Path.GetFileNameWithoutExtension(m.Value)) & Path.GetExtension(m.Value))
            ' user folder and names
            s = Regex.Replace(s, "(?i)(\\Users\\)[^\\/\r\n""']+", "$1<user>")
            For Each n In {Environment.UserName, Environment.MachineName}
                If Not String.IsNullOrEmpty(n) AndAlso n.Length >= 3 Then
                    s = Regex.Replace(s, "(?i)\b" & Regex.Escape(n) & "\b", If(n = Environment.UserName, "<user>", "<pc>"))
                End If
            Next
            Return s
        End Function

        Private Function SystemInfo(full As Boolean) As String
            Dim sb As New StringBuilder()
            sb.AppendLine("Add-on: " & _product & " " & _version)
            Try
                Dim fv = Process.GetCurrentProcess().MainModule.FileVersionInfo
                sb.AppendLine("Alibre Design: " & fv.ProductName & " " & fv.FileVersion)
            Catch
            End Try
            sb.AppendLine("Windows: " & WindowsName())
            If full Then
                sb.AppendLine(".NET: " & Environment.Version.ToString() & If(Environment.Is64BitProcess, " (64-bit)", " (32-bit)"))
                sb.AppendLine("Language: " & Globalization.CultureInfo.CurrentCulture.Name & " / UI " & Globalization.CultureInfo.CurrentUICulture.Name)
                Try
                    sb.AppendLine("Screens: " & String.Join(", ", Screen.AllScreens.Select(Function(sc) sc.Bounds.Width & "x" & sc.Bounds.Height)))
                Catch
                End Try
                ' the kind of computer: a virtual machine such as Parallels on a Mac behaves differently (windows, folders)
                Try
                    Using k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("HARDWARE\DESCRIPTION\System\BIOS")
                        If k IsNot Nothing Then sb.AppendLine("Computer: " & CStr(k.GetValue("SystemManufacturer", "")) & " " & CStr(k.GetValue("SystemProductName", "")))
                    End Using
                Catch
                End Try
                ' 3Dconnexion driver running (a SpaceMouse or not)
                Try
                    Dim dx = Process.GetProcesses().Any(Function(pr) pr.ProcessName.StartsWith("3Dx", StringComparison.OrdinalIgnoreCase))
                    sb.AppendLine("3Dconnexion driver: " & If(dx, "running", "not running"))
                Catch
                End Try
                Try
                    Using g = Graphics.FromHwnd(IntPtr.Zero)
                        sb.AppendLine("Screen scaling: " & CInt(g.DpiX / 96.0F * 100) & " %")
                    End Using
                Catch
                End Try
                sb.AppendLine("Created: " & DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"))
                sb.AppendLine("Names hidden: " & If(_hide.Checked, "yes", "no"))
            End If
            Return sb.ToString()
        End Function

        Private Shared Function WindowsName() As String
            Try
                Using k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("SOFTWARE\Microsoft\Windows NT\CurrentVersion")
                    Dim name = CStr(k.GetValue("ProductName", "Windows"))
                    Dim build = CStr(k.GetValue("CurrentBuild", ""))
                    If Integer.TryParse(build, Nothing) AndAlso CInt(build) >= 22000 Then name = name.Replace("Windows 10", "Windows 11")
                    Return name & " " & CStr(k.GetValue("DisplayVersion", "")) & " (build " & build & ")"
                End Using
            Catch
                Return Environment.OSVersion.VersionString
            End Try
        End Function
    End Class

    ''' <summary>Sends a report to the server - apart from the window, so it can be tested on its own (tests/ReportUpload).</summary>
    Friend Module ReportUpload

        ' multipart/form-data POST of the zip and the fields; returns the server's JSON answer (also for 4xx answers)
        Public Function Upload(url As String, zipPath As String, fields As Dictionary(Of String, String), log As Action(Of String)) As String
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or SecurityProtocolType.Tls12
            ' each step in the log, so a report that never arrives shows where it stopped (Parallels on a Mac, 2026-12-21)
            Dim uri As New Uri(url)
            Try
                Dim ips = Dns.GetHostAddresses(uri.Host)
                log("Report step: server " & uri.Host & " found (" & String.Join(", ", ips.Select(Function(a) a.ToString()).Take(2)) & ")")
            Catch ex As Exception
                log("Report step: server " & uri.Host & " not found - " & ex.Message)
            End Try
            Try
                Dim px = WebRequest.DefaultWebProxy?.GetProxy(uri)
                If px IsNot Nothing AndAlso px <> uri Then log("Report step: Windows sends it through a proxy (" & px.Host & ")")
            Catch
            End Try
            Dim started = DateTime.Now
            Dim boundary = "koch" & Guid.NewGuid().ToString("N")
            Dim req = CType(WebRequest.Create(url), HttpWebRequest)
            req.Method = "POST"
            req.ContentType = "multipart/form-data; boundary=" & boundary
            req.Headers.Add("X-Koch-Report", "1")
            req.UserAgent = "KOCH add-on report"
            req.Timeout = 60000
            Dim enc As New UTF8Encoding(False)
            Using body As New MemoryStream()
                For Each kv In fields
                    Dim part = "--" & boundary & vbCrLf & "Content-Disposition: form-data; name=""" & kv.Key & """" & vbCrLf & vbCrLf &
                               kv.Value & vbCrLf
                    Dim b = enc.GetBytes(part) : body.Write(b, 0, b.Length)
                Next
                Dim head = enc.GetBytes("--" & boundary & vbCrLf & "Content-Disposition: form-data; name=""report""; filename=""report.zip""" & vbCrLf &
                                        "Content-Type: application/zip" & vbCrLf & vbCrLf)
                body.Write(head, 0, head.Length)
                Dim zip = File.ReadAllBytes(zipPath) : body.Write(zip, 0, zip.Length)
                Dim tail = enc.GetBytes(vbCrLf & "--" & boundary & "--" & vbCrLf) : body.Write(tail, 0, tail.Length)
                req.ContentLength = body.Length
                log("Report step: sending " & (body.Length / 1024.0).ToString("0.0", Globalization.CultureInfo.InvariantCulture) & " KB")
                Using rs = req.GetRequestStream()
                    body.WriteTo(rs)
                End Using
            End Using
            log("Report step: sent, waiting for the server's answer")
            Try
                Using resp = CType(req.GetResponse(), HttpWebResponse), r As New StreamReader(resp.GetResponseStream(), Encoding.UTF8)
                    log("Report step: server answered " & CInt(resp.StatusCode) & " after " & (DateTime.Now - started).TotalSeconds.ToString("0.0", Globalization.CultureInfo.InvariantCulture) & " s")
                    Return r.ReadToEnd()
                End Using
            Catch ex As WebException When ex.Response IsNot Nothing
                log("Report step: server answered " & CInt(CType(ex.Response, HttpWebResponse).StatusCode) & " (an error) after " & (DateTime.Now - started).TotalSeconds.ToString("0.0", Globalization.CultureInfo.InvariantCulture) & " s")
                Using r As New StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8)
                    Return r.ReadToEnd()
                End Using
            End Try
        End Function

    End Module

End Namespace
