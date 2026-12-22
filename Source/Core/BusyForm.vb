' KOCH Tools - "please wait" while a screw is made: Alibre's windows take no clicks meanwhile
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License

Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Namespace KochTools

    Friend Class BusyForm
        Inherits Form

        <DllImport("user32.dll")> Private Shared Function EnableWindow(hWnd As IntPtr, enable As Boolean) As Boolean
        End Function

        <DllImport("user32.dll")> Private Shared Function SetForegroundWindow(hWnd As IntPtr) As Boolean
        End Function

        Private ReadOnly _owner As IntPtr

        Public Sub New(owner As IWin32Window, title As String, text As String)
            _owner = If(owner Is Nothing, IntPtr.Zero, owner.Handle)
            Ui.Refresh(0)
            FormBorderStyle = FormBorderStyle.FixedSingle
            ControlBox = False : ShowInTaskbar = False : TopMost = True
            StartPosition = FormStartPosition.CenterScreen
            BackColor = Color.White
            Text = "KOCH Tools"
            Dim w = Ui.Px(420)
            Dim t As New Label With {.Text = title, .Font = Ui.F(11, FontStyle.Bold), .AutoSize = False,
                                     .Location = New Point(Ui.Px(20), Ui.Px(18)), .Size = New Size(w - Ui.Px(40), Ui.Px(26))}
            Dim bar As New ProgressBar With {.Style = ProgressBarStyle.Marquee, .MarqueeAnimationSpeed = 30,
                                             .Location = New Point(Ui.Px(20), Ui.Px(50)), .Size = New Size(w - Ui.Px(40), Ui.Px(14))}
            Dim l As New Label With {.Text = text, .Font = Ui.F(9), .ForeColor = Color.DimGray, .AutoSize = False,
                                     .Location = New Point(Ui.Px(20), Ui.Px(74)), .Size = New Size(w - Ui.Px(40), Ui.Px(40))}
            Controls.AddRange({t, bar, l})
            ClientSize = New Size(w, Ui.Px(122))
            ' no clicks in Alibre while it works (given back in Dispose, also after an error)
            If _owner <> IntPtr.Zero Then EnableWindow(_owner, False)
            Show()
            Refresh()
        End Sub

        ''' <summary>Back on top - Alibre's new part window may have come in front.</summary>
        Public Sub Bring()
            Try
                TopMost = True
                BringToFront()
                Refresh()
            Catch
            End Try
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If _owner <> IntPtr.Zero Then
                EnableWindow(_owner, True)
                SetForegroundWindow(_owner)    ' back to the assembly
            End If
            MyBase.Dispose(disposing)
        End Sub
    End Class

End Namespace
