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
            ' stays on top, also when Alibre opens the new part's window
            Dim keep As New System.Windows.Forms.Timer With {.Interval = 500}
            AddHandler keep.Tick, Sub()
                                      f.TopMost = False
                                      f.TopMost = True
                                  End Sub
            keep.Start()
            _form = f
            Application.Run(f)
            keep.Dispose()
        End Sub

        ''' <summary>Kept for the callers - the window keeps itself on top.</summary>
        Public Sub Bring()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            Try
                Dim f = _form
                If f IsNot Nothing AndAlso f.IsHandleCreated Then f.BeginInvoke(New MethodInvoker(AddressOf f.Close))
            Catch
            End Try
            If _owner <> IntPtr.Zero Then
                EnableWindow(_owner, True)
                SetForegroundWindow(_owner)    ' back to the assembly
            End If
        End Sub
    End Class

End Namespace
