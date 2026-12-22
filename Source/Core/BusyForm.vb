' KOCH Tools - "please wait" while a screw is made: Alibre's windows take no clicks meanwhile.
' The little window runs on its own thread, so its bar keeps moving while Alibre is busy building.
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License

Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Threading
Imports System.Windows.Forms

Namespace KochTools

    Friend NotInheritable Class BusyForm
        Implements IDisposable

        <DllImport("user32.dll")> Private Shared Function EnableWindow(hWnd As IntPtr, enable As Boolean) As Boolean
        End Function
        <DllImport("user32.dll")> Private Shared Function SetForegroundWindow(hWnd As IntPtr) As Boolean
        End Function
        <DllImport("user32.dll")> Private Shared Function SendMessageTimeout(hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As IntPtr,
                                                                            flags As Integer, timeout As Integer, ByRef result As IntPtr) As IntPtr
        End Function

        <DllImport("user32.dll")> Private Shared Function SetWindowPos(hWnd As IntPtr, after As IntPtr, x As Integer, y As Integer, cx As Integer, cy As Integer, flags As Integer) As Boolean
        End Function
        <DllImport("user32.dll")> Private Shared Function WindowFromPoint(p As Point) As IntPtr
        End Function
        <DllImport("user32.dll")> Private Shared Function GetAncestor(hWnd As IntPtr, flags As Integer) As IntPtr
        End Function
        <DllImport("user32.dll", CharSet:=CharSet.Unicode)> Private Shared Function GetWindowText(hWnd As IntPtr, sb As System.Text.StringBuilder, n As Integer) As Integer
        End Function
        <DllImport("user32.dll")> Private Shared Function IsWindowVisible(hWnd As IntPtr) As Boolean
        End Function
        Private Shared ReadOnly HWND_TOPMOST As New IntPtr(-1)
        <DllImport("user32.dll")> Private Shared Function GetForegroundWindow() As IntPtr
        End Function
        <DllImport("user32.dll")> Private Shared Function IsIconic(hWnd As IntPtr) As Boolean
        End Function

        Private Delegate Function EnumProc(h As IntPtr, l As IntPtr) As Boolean
        <DllImport("user32.dll")> Private Shared Function EnumWindows(cb As EnumProc, l As IntPtr) As Boolean
        End Function
        <DllImport("user32.dll")> Private Shared Function GetWindowThreadProcessId(h As IntPtr, ByRef pid As Integer) As Integer
        End Function

        ''' <summary>How many visible windows of Alibre (this process) have a title starting with this text.</summary>
        Private Shared Function WindowsOf(prefix As String) As Integer
            If String.IsNullOrEmpty(prefix) Then Return 0
            Dim mine = Diagnostics.Process.GetCurrentProcess().Id, n = 0
            EnumWindows(Function(h, l)
                            Dim pid = 0
                            GetWindowThreadProcessId(h, pid)
                            If pid = mine AndAlso IsWindowVisible(h) AndAlso TitleOf(h).StartsWith(prefix, StringComparison.OrdinalIgnoreCase) Then n += 1
                            Return True
                        End Function, IntPtr.Zero)
            Return n
        End Function

        ''' <summary>Set before Dispose: the window stays until Alibre no longer shows a window with this title
        ''' (the part's window closes in Alibre a few seconds after the add-on has asked for it).</summary>
        Public Property WaitForGone As String = ""

        Private Shared Function TitleOf(h As IntPtr) As String
            Dim sb As New System.Text.StringBuilder(256)
            GetWindowText(h, sb, 256)
            Return sb.ToString()
        End Function
        Private _covered As Boolean        ' logged once, to see what hides the window

        Private _done As Boolean           ' set by Dispose: the add-on's own work is over
        Private _doneAt As DateTime
        Private _answers As Integer        ' Alibre's window answered quickly this many times in a row

        Private ReadOnly _owner As IntPtr
        Private _form As Form
        Private ReadOnly _ready As New ManualResetEvent(False)

        Public Sub New(owner As IWin32Window, title As String, text As String)
            _owner = If(owner Is Nothing, IntPtr.Zero, owner.Handle)
            Ui.Refresh(0)
            Dim th As New Thread(Sub() Run(title, text)) With {.IsBackground = True}
            th.SetApartmentState(ApartmentState.STA)
            th.Start()
            _ready.WaitOne(3000)
            ' no clicks in Alibre while it works (given back in Dispose, also after an error)
            If _owner <> IntPtr.Zero Then EnableWindow(_owner, False)
        End Sub

        Private Sub Run(title As String, text As String)
            Dim f As New Form With {.FormBorderStyle = FormBorderStyle.FixedSingle, .ControlBox = False, .ShowInTaskbar = False,
                                    .TopMost = True, .StartPosition = FormStartPosition.CenterScreen, .BackColor = Color.White,
                                    .Text = "KOCH Tools"}
            Dim w = Ui.Px(420)
            f.Controls.Add(New Label With {.Text = title, .Font = Ui.F(11, FontStyle.Bold), .AutoSize = False,
                                           .Location = New Point(Ui.Px(20), Ui.Px(18)), .Size = New Size(w - Ui.Px(40), Ui.Px(26))})
            f.Controls.Add(New ProgressBar With {.Style = ProgressBarStyle.Marquee, .MarqueeAnimationSpeed = 30,
                                                 .Location = New Point(Ui.Px(20), Ui.Px(50)), .Size = New Size(w - Ui.Px(40), Ui.Px(14))})
            f.Controls.Add(New Label With {.Text = text, .Font = Ui.F(9), .ForeColor = Color.DimGray, .AutoSize = False,
                                           .Location = New Point(Ui.Px(20), Ui.Px(74)), .Size = New Size(w - Ui.Px(40), Ui.Px(40))})
            f.ClientSize = New Size(w, Ui.Px(122))
            AddHandler f.Shown, Sub() _ready.Set()
            ' stays on top, also when Alibre opens the new part's window - and when the add-on is done, it waits
            ' until Alibre itself has finished (closing the part window, drawing the screw in the assembly):
            ' Alibre's window must answer at once three times in a row, at most 30 s
            Dim keep As New System.Windows.Forms.Timer With {.Interval = 100}
            Dim ticks = 0
            AddHandler keep.Tick, Sub()
                                      ' top of the topmost windows, without taking the focus (no TopMost on/off: that let it drop)
                                      SetWindowPos(f.Handle, HWND_TOPMOST, 0, 0, 0, 0, &H1 Or &H2 Or &H10 Or &H40)
                                      ' what is on top of it? (logged once - to find out what hides it)
                                      Try
                                          Dim c = f.PointToScreen(New Point(f.ClientSize.Width \ 2, f.ClientSize.Height \ 2))
                                          Dim top = GetAncestor(WindowFromPoint(c), 2)
                                          If Not _covered AndAlso (top <> f.Handle OrElse Not IsWindowVisible(f.Handle)) Then
                                              _covered = True
                                              Dim sb As New System.Text.StringBuilder(256)
                                              GetWindowText(top, sb, 256)
                                              Plugin.Log("Wait window covered by '" & sb.ToString() & "' (visible=" & IsWindowVisible(f.Handle) & ")")
                                          End If
                                      Catch
                                      End Try
                                      ' once a second: how the window is (to find out why it is not seen - remove when solved)
                                      If ticks Mod 10 = 0 Then
                                          Try
                                              Plugin.Log(String.Format("Wait window {0:0.0} s: visible={1} minimized={2} at {3} in front: '{4}' done={5} part windows={6}",
                                                         ticks / 10.0, IsWindowVisible(f.Handle), IsIconic(f.Handle), f.Bounds, TitleOf(GetForegroundWindow()), _done, WindowsOf(WaitForGone)))
                                          Catch
                                          End Try
                                      End If
                                      ticks += 1
                                      If ticks Mod 3 <> 0 Then Return
                                      If Not _done Then Return
                                      ' done when Alibre's window answers at once AND the part's own window has gone
                                      Dim r As IntPtr
                                      Dim ok = _owner = IntPtr.Zero OrElse
                                               SendMessageTimeout(_owner, 0, IntPtr.Zero, IntPtr.Zero, 2, 150, r) <> IntPtr.Zero
                                      If ok AndAlso WindowsOf(WaitForGone) > 0 Then ok = False
                                      _answers = If(ok, _answers + 1, 0)
                                      If _answers >= 5 OrElse (DateTime.Now - _doneAt).TotalSeconds > 30 Then
                                          keep.Stop()
                                          GiveBack()
                                          f.Close()
                                      End If
                                  End Sub
            keep.Start()
            _form = f
            AddHandler f.FormClosed, Sub(s2, e2) Plugin.Log("Wait window closed (" & e2.CloseReason.ToString() & ") after " & (ticks / 10.0).ToString("0.0") & " s")
            Application.Run(f)
            keep.Dispose()
        End Sub

        ''' <summary>Kept for the callers - the window keeps itself on top.</summary>
        Public Sub Bring()
        End Sub

        ''' <summary>The add-on's work is done: the window closes by itself as soon as Alibre has finished too - and only
        ''' then Alibre takes clicks again.</summary>
        Public Sub Dispose() Implements IDisposable.Dispose
            If _done Then Return
            _doneAt = DateTime.Now
            _done = True
            ' no window of its own (it did not start): give Alibre back at once
            If _form Is Nothing Then GiveBack()
        End Sub

        ''' <summary>Alibre takes clicks again (clicks made while it was busy would otherwise all land afterwards).</summary>
        Private Sub GiveBack()
            If _owner <> IntPtr.Zero Then
                EnableWindow(_owner, True)
                SetForegroundWindow(_owner)    ' back to the assembly
            End If
        End Sub
    End Class

End Namespace
