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
            Dim keep As New System.Windows.Forms.Timer With {.Interval = 300}
            AddHandler keep.Tick, Sub()
                                      f.TopMost = False
                                      f.TopMost = True
                                      If Not _done Then Return
                                      Dim r As IntPtr
                                      Dim ok = _owner = IntPtr.Zero OrElse
                                               SendMessageTimeout(_owner, 0, IntPtr.Zero, IntPtr.Zero, 2, 150, r) <> IntPtr.Zero
                                      _answers = If(ok, _answers + 1, 0)
                                      If _answers >= 3 OrElse (DateTime.Now - _doneAt).TotalSeconds > 30 Then
                                          keep.Stop()
                                          GiveBack()
                                          f.Close()
                                      End If
                                  End Sub
            keep.Start()
            _form = f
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
