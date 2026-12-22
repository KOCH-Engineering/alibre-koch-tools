' KOCH Tools - one scale for every window
' (c) 2026 KOCH Engineering - MIT License

Imports System.Drawing
Imports System.Windows.Forms

Namespace KochTools

    ''' <summary>All windows are laid out in pixels at 100 %. With Windows at 125 % or 150 % the text used to grow and the
    ''' layout did not, so buttons and names were cut off. Now every length goes through Px and every font through F, so
    ''' text and layout always grow together.</summary>
    Friend NotInheritable Class Ui
        Private Sub New()
        End Sub

        Private Shared _k As Single = 0

        ''' <summary>1 at 100 %, 1.25 at 125 % ...</summary>
        Friend Shared Property K As Single
            Get
                If _k <= 0 Then Refresh(0)
                Return _k
            End Get
            Set(value As Single)
                _k = value
            End Set
        End Property

        ''' <summary>Only for tests: a fixed scale instead of Windows' own (0 = off).</summary>
        Friend Shared Forced As Single = 0

        ''' <summary>Reads Windows' scale again. A window of this height (at 100 %) must fit on the screen: on a small screen
        ''' the whole window gets a little smaller instead of running off the bottom.</summary>
        Friend Shared Sub Refresh(height As Integer)
            Dim s As Single = 1
            Try
                Using g = Graphics.FromHwnd(IntPtr.Zero)
                    s = If(Forced > 0, Forced, g.DpiX / 96.0F)
                End Using
                If height > 0 Then
                    Dim room = Screen.FromPoint(Cursor.Position).WorkingArea.Height - SystemInformation.CaptionHeight - 16
                    s = Math.Min(s, room / CSng(height))
                End If
            Catch
            End Try
            _k = Math.Max(1.0F, s)
        End Sub

        ''' <summary>For the copyright line: "2026", and from next year "2026–2027" and so on by itself.</summary>
        Friend Shared Function Years(now As Date) As String
            Return If(now.Year > 2026, "2026–" & now.Year, "2026")
        End Function

        Friend Shared Function Px(v As Integer) As Integer
            Return CInt(Math.Round(v * K, MidpointRounding.AwayFromZero))
        End Function

        ''' <summary>A font by its size in points at 100 %, scaled like the layout (in pixels, not by Windows).</summary>
        Friend Shared Function F(points As Single, Optional style As FontStyle = FontStyle.Regular) As Font
            Return New Font("Segoe UI", points * 96.0F / 72.0F * K, style, GraphicsUnit.Pixel)
        End Function
    End Class

End Namespace
