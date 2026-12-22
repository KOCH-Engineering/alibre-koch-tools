' KOCH Tools - colour palette helper window: intro, 12 trials (click the patch that differs), suggestion
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License

Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms

Namespace KochTools

    Friend Class PaletteForm
        Inherits Form

        Private Shared ReadOnly LevelsLM As Double() = {0.12, 0.07, 0.04, 0.022}
        Private Shared ReadOnly LevelsS As Double() = {0.6, 0.38, 0.22, 0.12}

        Private ReadOnly _title As New Label
        Private ReadOnly _text As New Label
        Private ReadOnly _patches(2) As Panel
        Private ReadOnly _next As New Button
        Private ReadOnly _close As New Button
        Private ReadOnly _use As New Button
        Private ReadOnly _rnd As New Random()
        Private _trials As List(Of Integer())     ' {axis, level index}
        Private _n As Integer = -1
        Private _odd As Integer
        Private ReadOnly _score(2) As Integer
        Private ReadOnly _current As String

        Public Sub New()
            _current = Palette.Current()
            Ui.Refresh(460)
            Text = "KOCH Tools – Colour palette"
            FormBorderStyle = FormBorderStyle.FixedDialog
            MaximizeBox = False : MinimizeBox = False : ShowInTaskbar = False
            StartPosition = FormStartPosition.CenterParent
            BackColor = Color.White
            Font = Ui.F(9.5F)
            Dim w = Ui.Px(520), x = Ui.Px(20)
            ClientSize = New Size(w, Ui.Px(440))

            _title.Font = Ui.F(12, FontStyle.Bold)
            _title.SetBounds(x, Ui.Px(16), w - 2 * x, Ui.Px(28))
            Controls.Add(_title)
            _text.SetBounds(x, Ui.Px(50), w - 2 * x, Ui.Px(120))
            Controls.Add(_text)

            Dim size = Ui.Px(130), gap = Ui.Px(24)
            Dim left = (w - 3 * size - 2 * gap) \ 2
            Dim back As New Panel With {.BackColor = Palette.Background}
            back.SetBounds(x, Ui.Px(150), w - 2 * x, Ui.Px(200))
            back.Visible = False
            For i = 0 To 2
                Dim idx = i
                _patches(i) = New Panel With {.Cursor = Cursors.Hand}
                _patches(i).SetBounds(left - x + i * (size + gap), (back.Height - size) \ 2, size, size)
                AddHandler _patches(i).Click, Sub() Answer(idx)
                ' the same thin dark frame on every square, so you see where the three are - the grey ones are
                ' exactly the background's grey
                AddHandler _patches(i).Paint, Sub(sn, pe)
                                                   Dim pnl = CType(sn, Panel)
                                                   Using pen As New Pen(Color.FromArgb(60, 60, 60), Ui.Px(2))
                                                       pe.Graphics.DrawRectangle(pen, Ui.Px(1), Ui.Px(1), pnl.Width - Ui.Px(2), pnl.Height - Ui.Px(2))
                                                   End Using
                                               End Sub
                back.Controls.Add(_patches(i))
            Next
            Controls.Add(back)
            back.Tag = "test"

            _next.SetBounds(w - x - Ui.Px(220), ClientSize.Height - Ui.Px(48), Ui.Px(110), Ui.Px(32))
            AddHandler _next.Click, AddressOf OnNext
            Controls.Add(_next)
            _close.Text = "Close"
            _close.DialogResult = DialogResult.Cancel
            _close.SetBounds(w - x - Ui.Px(104), ClientSize.Height - Ui.Px(48), Ui.Px(104), Ui.Px(32))
            _use.SetBounds(x, ClientSize.Height - Ui.Px(48), Ui.Px(250), Ui.Px(32))
            _use.Visible = False
            AddHandler _use.Click, AddressOf OnUse
            Controls.Add(_use)
            Controls.Add(_close)
            CancelButton = _close
            ShowIntro()
        End Sub

        Private ReadOnly Property TestArea As Panel
            Get
                Return Controls.OfType(Of Panel)().First(Function(p) CStr(p.Tag) = "test")
            End Get
        End Property

        Private Sub ShowIntro()
            _title.Text = "Which colour palette suits your eyes?"
            _text.Text = "Alibre Design has colour palettes for people who see some colours less strongly – " &
                "you choose them with the palette button at the top right of Alibre's title bar." & vbCrLf & vbCrLf &
                "This short test shows three grey squares 12 times. One of them has a faint tint: click it – guess if you cannot see it. " &
                "It takes about a minute. The result is a suggestion for a palette, not a diagnosis." & vbCrLf & vbCrLf &
                "Palette now: " & If(_current = "", "(not known yet – Alibre saves it when it closes)", _current)
            _text.Height = Ui.Px(300)
            _next.Text = "Start"
            _next.Visible = True
            TestArea.Visible = False
        End Sub

        Private Sub OnNext(sender As Object, e As EventArgs)
            If _n < 0 OrElse _n >= 12 Then
                ' (re)start: 4 levels per axis, mixed, easiest first within each round
                Array.Clear(_score, 0, 3)
                _trials = New List(Of Integer())
                For lv = 0 To 3
                    Dim l = lv
                    Dim round = {0, 1, 2}.OrderBy(Function(a) _rnd.Next()).Select(Function(a) New Integer() {a, l}).ToList()
                    _trials.AddRange(round)
                Next
                _n = 0
                _use.Visible = False
                _text.Height = Ui.Px(90)
                _next.Visible = False
                TestArea.Visible = True
                ShowTrial()
            End If
        End Sub

        Private Sub ShowTrial()
            Dim t = _trials(_n)
            _title.Text = "Click the square that is different   (" & (_n + 1) & " of 12)"
            _text.Text = "Look at the squares for a moment. If they all look the same, just pick one."
            _odd = _rnd.Next(3)
            Dim level = If(t(0) = 2, LevelsS(t(1)), LevelsLM(t(1)))
            Dim odd = Palette.Shifted(t(0), level)
            Dim grey = Palette.Shifted(t(0), 0)
            For i = 0 To 2
                _patches(i).BackColor = If(i = _odd, odd, grey)
                _patches(i).Invalidate()
            Next
        End Sub

        Private Sub Answer(i As Integer)
            If _n < 0 OrElse _n >= 12 Then Return
            If i = _odd Then _score(_trials(_n)(0)) += 1
            _n += 1
            If _n < 12 Then
                ShowTrial()
            Else
                ShowResult()
            End If
        End Sub

        Private Sub ShowResult()
            TestArea.Visible = False
            Dim pick = Palette.Suggest(_score)
            Plugin.Log("Palette test: red " & _score(0) & "/4, green " & _score(1) & "/4, blue " & _score(2) & "/4 -> " &
                       If(pick = "", "any palette", pick) & " (palette now: " & If(_current = "", "?", _current) & ")")
            Dim t = "You found the tint: red " & _score(0) & " of 4 · green " & _score(1) & " of 4 · blue " & _score(2) & " of 4." & vbCrLf & vbCrLf
            If pick = "" Then
                _title.Text = "Any palette will do"
                t &= "You saw the faint tints on all three colours, so you can keep the palette you like."
            ElseIf pick = _current Then
                _title.Text = "Suggestion: " & pick & " – you already use it"
                t &= "The test points to the palette you have chosen."
            Else
                _title.Text = "Suggestion: " & pick
                t &= "Click the palette button at the top right of Alibre's title bar and choose " & pick & " (or Dark Mode " & pick & "). " &
                     "Use it for a few days and see if selected faces, the edge under the mouse and sketch states are easier to tell apart." &
                     vbCrLf & vbCrLf & "You can always go back" & If(_current = "", ".", " to " & _current & ".")
            End If
            t &= vbCrLf & vbCrLf & "This is a suggestion from a short test on your own screen – not a diagnosis."
            _text.Height = Ui.Px(300)
            _text.Text = t
            _next.Text = "Test again"
            _next.Visible = True
            ' switch Alibre to the suggested palette - only when the user clicks it
            ' (switched off 2026-12-22: setting the skin palette from here left Alibre's 3D view empty -
            '  Alibre's own palette button does more; until that is known the user chooses it there)
            ' (switched off 2026-12-22 20:10: Alibre showed an error in a sketch with a scheme made by it - until the
            '  cause is found the 3D colours are not changed by the add-on)
            If False AndAlso pick <> "" Then
                _use.Text = "Make 3D colour schemes"
                _use.Tag = pick
                _use.Enabled = True
                _use.Visible = True
            End If
        End Sub

        ''' <summary>Adds a canvas colour scheme for the suggested kind and chooses it - Alibre's icon palette is
        ''' left to the user (Alibre's own palette button).</summary>
        Private Sub OnUse(sender As Object, e As EventArgs)
            Dim pick = CStr(_use.Tag)
            Try
                Cursor.Current = Cursors.WaitCursor
                Dim name = CanvasScheme.Make(pick)
                _use.Text = "✓ 3D colours made"
                _use.Enabled = False
                _text.Text &= vbCrLf & vbCrLf & "Six colour schemes for the 3D view were added - KOCH Deuteranopia, Protanopia and " &
                              "Tritanopia, each dark and light. The 3D view now uses '" & name & "'. Your own schemes are unchanged - " &
                              "choose another in Options > Display > Color Scheme." & vbCrLf & vbCrLf &
                              "For the icons, choose " & pick & " - or Dark Mode " & pick & " - with the palette button in Alibre's title bar."
            Catch ex As Exception
                Plugin.Log("Making the 3D colours failed: " & ex.ToString())
                MessageBox.Show(Me, "The 3D colours could not be made (" & ex.Message & ").", Text, MessageBoxButtons.OK, MessageBoxIcon.Information)
            Finally
                Cursor.Current = Cursors.Default
            End Try
        End Sub

    End Class

End Namespace
