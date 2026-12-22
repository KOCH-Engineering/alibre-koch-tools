' KOCH Tools - reloads the core by itself when a new one is installed
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License
'
' A new core installed while Alibre runs (installer /S /HOT, or by hand) is picked up by itself - there is no
' "Reload add-on" menu item any more. The file is compared by its hash, so a test build with the same version
' number counts too. Never while one of the add-on's windows is open. Same design as in 3Dconnexion Keys.

Imports System.IO
Imports System.Security.Cryptography
Imports System.Windows.Forms

Namespace KochTools

    Friend NotInheritable Class CoreWatch
        Implements IDisposable

        Private ReadOnly _file As String
        Private ReadOnly _reload As Action
        Private ReadOnly _log As Action(Of String)
        Private ReadOnly _hash As String
        Private ReadOnly _watch As FileSystemWatcher
        Private ReadOnly _timer As Timer
        Private _changedAt As DateTime = DateTime.MinValue
        Private _reloading As Boolean

        Public Sub New(folder As String, fileName As String, reload As Action, log As Action(Of String))
            _file = Path.Combine(folder, fileName)
            _reload = reload
            _log = log
            If reload Is Nothing Then Return
            Try
                _hash = HashOf(_file)
                _watch = New FileSystemWatcher(folder, fileName) With {
                    .NotifyFilter = NotifyFilters.LastWrite Or NotifyFilters.Size Or NotifyFilters.FileName}
                Dim changed As FileSystemEventHandler = Sub(s, e) _changedAt = DateTime.Now
                AddHandler _watch.Changed, changed
                AddHandler _watch.Created, changed
                AddHandler _watch.Renamed, Sub(s, e) _changedAt = DateTime.Now
                _watch.EnableRaisingEvents = True
                _timer = New Timer With {.Interval = 1000}
                AddHandler _timer.Tick, AddressOf OnTick
                _timer.Start()
            Catch ex As Exception
                _log?.Invoke("Watching the core file failed: " & ex.Message)
            End Try
        End Sub

        Private Shared Function HashOf(file As String) As String
            Try
                Using sha = SHA256.Create(), fs = New FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                    Return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "")
                End Using
            Catch
                Return ""
            End Try
        End Function

        ' 2 s after the last change, when no window of the add-on is open
        Private Sub OnTick(sender As Object, e As EventArgs)
            If _reloading OrElse _changedAt = DateTime.MinValue Then Return
            If (DateTime.Now - _changedAt).TotalSeconds < 2 Then Return
            For Each f As Form In Application.OpenForms
                If f.GetType().Assembly Is GetType(CoreWatch).Assembly AndAlso f.Visible Then Return
            Next
            _changedAt = DateTime.MinValue
            Dim now = HashOf(_file)
            If now = "" OrElse now = _hash Then Return
            _reloading = True
            _timer.Stop()
            _log?.Invoke("A new core was installed - reloading by itself")
            Dim reload = _reload
            ' not from inside this core's own timer tick: the reload disposes this core
            Dim t As New Timer With {.Interval = 50}
            AddHandler t.Tick, Sub()
                                   t.Stop()
                                   t.Dispose()
                                   Try
                                       reload()
                                   Catch ex As Exception
                                       _log?.Invoke("Reload failed: " & ex.Message)
                                   End Try
                               End Sub
            t.Start()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            Try
                If _timer IsNot Nothing Then _timer.Stop() : _timer.Dispose()
                If _watch IsNot Nothing Then _watch.Dispose()
            Catch
            End Try
        End Sub
    End Class

End Namespace
