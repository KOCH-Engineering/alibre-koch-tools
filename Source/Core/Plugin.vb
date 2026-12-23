' KOCH Tools - core
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License
'
' Created by the loader (KochTools.dll) with the add-on folder and a log callback.
' Alibre objects are used late-bound (Option Strict Off), so the core needs no Alibre references.

Imports System.Windows.Forms

Namespace KochTools

    Public Class Plugin
        Implements IDisposable

        Public Const Title As String = "KOCH Tools"
        Public Shared Property AddOnFolder As String = ""
        Private Shared _log As Action(Of String)

        Public Shared Sub Log(message As String)
            Try
                _log?.Invoke(message)
            Catch
            End Try
        End Sub

        Public Shared ReadOnly Property Version As String
            Get
                Dim v = GetType(Plugin).Assembly.GetName().Version
                Return v.Major & "." & v.Minor & "." & v.Build
            End Get
        End Property

        Private _watch As CoreWatch

        Public Sub New(installFolder As String, logIt As Action(Of String))
            Me.New(installFolder, logIt, Nothing)
        End Sub

        Public Sub New(installFolder As String, logIt As Action(Of String), reloadIt As Action)
            AddOnFolder = installFolder
            _log = logIt
            Log("Core " & Version & " loaded")
            Try
                Updater.Start("KOCH Tools", "alibre-koch-tools", "KOCH-Tools-Setup-", Version, logIt, 40000, IO.Path.Combine(installFolder, "KochTools.ico"), reloadIt)
            Catch
            End Try
            Try
                ReportUpload.SendKeptLater("KOCH Tools", logIt, 90000)   ' reports that could not be sent before
            Catch
            End Try
            _watch = New CoreWatch(installFolder, "KochTools.Core.dll", reloadIt, AddressOf Log)
            ' Dark Mode Deuteranopia / Protanopia / Tritanopia in Alibre's own palette list - and chosen again at start if it
            ' was the user's (Alibre looks for it before the add-on has added it, and ends half-way: white texts)
            DarkPalette.Register()
            DarkPalette.RestoreAtStart()
        End Sub

        Public Sub ShowAbout(owner As IWin32Window)
            Using f As New AboutForm()
                f.ShowDialog(owner)
            End Using
        End Sub

        ''' <summary>Screw generator: makes (or reuses) the part and opens it or puts it into the open assembly.</summary>
        Public Sub Screw(owner As IWin32Window, session As Object, root As Object)
            Using f As New ScrewForm(session)
                If f.ShowDialog(owner) <> DialogResult.OK Then Return
                ScrewBuilder.Place(owner, root, session, f.Spec, f.Quantity)
            End Using
        End Sub

        ''' <summary>Colour palette helper: a short test and a suggestion - never a diagnosis.</summary>
        Public Sub Palette(owner As IWin32Window)
            Using f As New PaletteForm()
                f.ShowDialog(owner)
            End Using
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            If _watch IsNot Nothing Then _watch.Dispose()
        End Sub
    End Class

End Namespace
