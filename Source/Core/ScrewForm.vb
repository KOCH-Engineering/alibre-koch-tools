' KOCH Tools - the screw window: type M3x25, choose the finish, click Make
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License

Option Strict Off

Imports System.Drawing
Imports System.Windows.Forms

Namespace KochTools

    Friend Class ScrewForm
        Inherits Form

        Public Spec As ScrewSpec
        Public Quantity As Integer = 1

        Private ReadOnly _size As New TextBox
        Private ReadOnly _finish As New ComboBox
        Private ReadOnly _modelled As New CheckBox
        Private ReadOnly _qty As New NumericUpDown
        Private ReadOnly _info As New Label
        Private ReadOnly _ok As New Button
        Private ReadOnly _settings As Settings = Settings.Load()
        Private ReadOnly _assembly As Boolean
        Private ReadOnly _tiles As New Collections.Generic.List(Of Panel)
        Private ReadOnly _title As New Label
        Private ReadOnly _hint As New Label
        Private _head As HeadType = HeadType.SocketCap

        Public Sub New(session As Object)
            Try
                _assembly = session IsNot Nothing AndAlso CInt(session.SessionType) = 2
            Catch
            End Try
            Ui.Refresh(300)
            Text = "KOCH Tools – Screw"
            FormBorderStyle = FormBorderStyle.FixedDialog
            MaximizeBox = False : MinimizeBox = False : ShowInTaskbar = False
            StartPosition = FormStartPosition.CenterParent
            BackColor = Color.White
            Font = Ui.F(9)
            Dim w = Ui.Px(600), x = Ui.Px(16), lw = Ui.Px(110)
            _head = CType(Math.Max(0, Math.Min(_settings.LastHead, Screws.Standards.Length - 1)), HeadType)

            Dim y = Ui.Px(14)
            ' the standard, chosen by how the screw looks (more kinds can be added here later)
            Dim tw = Ui.Px(106), gap = Ui.Px(8)
            For i = 0 To Screws.Standards.Length - 1
                Dim idx = i
                Dim tile As New Panel With {.Cursor = Cursors.Hand, .Tag = i}
                tile.SetBounds(x + i * (tw + gap), y, tw, Ui.Px(96))
                AddHandler tile.Paint, Sub(s, e) PaintTile(e.Graphics, CType(s, Panel), idx)
                AddHandler tile.Click, Sub() SelectHead(CType(idx, HeadType))
                _tiles.Add(tile)
                Controls.Add(tile)
            Next
            y += Ui.Px(104)
            _title.Font = Ui.F(10.5F, FontStyle.Bold)
            _title.AutoSize = True
            _title.Location = New Point(x, y)
            Controls.Add(_title)
            y += Ui.Px(30)
            Controls.Add(New Label With {.Text = "Size", .AutoSize = True, .Location = New Point(x, y + Ui.Px(4))})
            _size.Text = _settings.LastScrew
            _size.Font = Ui.F(11)
            _size.SetBounds(x + lw, y, Ui.Px(120), Ui.Px(26))
            Controls.Add(_size)
            _hint.ForeColor = Color.Gray : _hint.AutoSize = True
            _hint.Location = New Point(x + lw + Ui.Px(128), y + Ui.Px(5))
            Controls.Add(_hint)
            y += Ui.Px(36)
            Controls.Add(New Label With {.Text = "Finish", .AutoSize = True, .Location = New Point(x, y + Ui.Px(3))})
            _finish.DropDownStyle = ComboBoxStyle.DropDownList
            _finish.Items.AddRange(ScrewSpec.FinishNames)
            _finish.SelectedIndex = Math.Max(0, Math.Min(_settings.LastFinish, ScrewSpec.FinishNames.Length - 1))
            _finish.SetBounds(x + lw, y, Ui.Px(220), Ui.Px(24))
            Controls.Add(_finish)
            y += Ui.Px(34)
            _modelled.Text = "Modelled thread (ISO metric, true geometry)"
            _modelled.Checked = _settings.Modelled
            _modelled.AutoSize = True
            _modelled.Location = New Point(x + lw, y)
            Controls.Add(_modelled)
            y += Ui.Px(30)
            If _assembly Then
                Controls.Add(New Label With {.Text = "How many", .AutoSize = True, .Location = New Point(x, y + Ui.Px(3))})
                _qty.Minimum = 1 : _qty.Maximum = 100 : _qty.Value = 1
                _qty.SetBounds(x + lw, y, Ui.Px(60), Ui.Px(24))
                Controls.Add(_qty)
                y += Ui.Px(34)
            End If
            _info.ForeColor = Color.DimGray
            _info.SetBounds(x, y, w - 2 * x, Ui.Px(64))
            Controls.Add(_info)
            y += Ui.Px(68)

            _ok.Text = If(_assembly, "Insert", "Make")
            _ok.SetBounds(w - x - Ui.Px(190), y, Ui.Px(90), Ui.Px(30))
            AddHandler _ok.Click, AddressOf OnOk
            Controls.Add(_ok)
            Dim cancel As New Button With {.Text = "Cancel", .DialogResult = DialogResult.Cancel}
            cancel.SetBounds(w - x - Ui.Px(92), y, Ui.Px(90), Ui.Px(30))
            Controls.Add(cancel)
            Dim folder As New LinkLabel With {.Text = "Screw folder", .AutoSize = True, .LinkBehavior = LinkBehavior.HoverUnderline,
                                              .Location = New Point(x, y + Ui.Px(7))}
            AddHandler folder.LinkClicked, Sub()
                                               Try
                                                   IO.Directory.CreateDirectory(_settings.ScrewFolder)
                                                   Diagnostics.Process.Start(_settings.ScrewFolder)
                                               Catch
                                               End Try
                                           End Sub
            Controls.Add(folder)
            AcceptButton = _ok : CancelButton = cancel
            ClientSize = New Size(w, y + Ui.Px(44))

            AddHandler _size.TextChanged, AddressOf UpdateInfo
            AddHandler _finish.SelectedIndexChanged, AddressOf UpdateInfo
            AddHandler _modelled.CheckedChanged, AddressOf UpdateInfo
            SelectHead(_head)
        End Sub

        Private Sub SelectHead(h As HeadType)
            _head = h
            _title.Text = Screws.HeadNames(CInt(h)) & Screws.Noun(h) & ", " & Screws.Standard(h)
            _hint.Text = If(h = HeadType.HexNut OrElse h = HeadType.SquareNut, "e.g. M3", "e.g. M3x25")
            For Each t In _tiles
                t.Invalidate()
            Next
            UpdateInfo(Nothing, EventArgs.Empty)
        End Sub

        ''' <summary>A side view of the screw kind, drawn in code (grey) - the chosen one framed in orange.</summary>
        Private Sub PaintTile(g As Graphics, tile As Panel, idx As Integer)
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            Dim chosen = (CInt(_head) = idx)
            Dim w = tile.Width, h = tile.Height
            Using bg As New SolidBrush(If(chosen, Color.FromArgb(255, 246, 235), Color.FromArgb(246, 247, 249)))
                g.FillRectangle(bg, 0, 0, w, h)
            End Using
            Using pen As New Pen(If(chosen, Color.FromArgb(247, 147, 30), Color.FromArgb(220, 222, 226)), If(chosen, Ui.Px(2), 1))
                g.DrawRectangle(pen, 1, 1, w - 3, h - 3)
            End Using
            Using metal As New SolidBrush(Color.FromArgb(120, 126, 136)), dark As New SolidBrush(Color.FromArgb(70, 74, 82)),
                  hole As New SolidBrush(If(chosen, Color.FromArgb(255, 246, 235), Color.FromArgb(246, 247, 249)))
                Dim kind = CType(idx, HeadType)
                If kind = HeadType.HexNut OrElse kind = HeadType.SquareNut Then
                    ' nut seen from the front
                    Dim cxN = w / 2.0F, cyN = h * 0.3F, rN = h * 0.22F
                    If kind = HeadType.HexNut Then
                        Dim pts(5) As PointF
                        For i = 0 To 5
                            Dim a = i * Math.PI / 3
                            pts(i) = New PointF(cxN + rN * CSng(Math.Cos(a)), cyN + rN * CSng(Math.Sin(a)))
                        Next
                        g.FillPolygon(dark, pts)
                    Else
                        g.FillRectangle(dark, cxN - rN * 0.86F, cyN - rN * 0.86F, rN * 1.72F, rN * 1.72F)
                    End If
                    g.FillEllipse(hole, cxN - rN * 0.45F, cyN - rN * 0.45F, rN * 0.9F, rN * 0.9F)
                Else
                    ' screw lying down: head left, shank right
                    Dim cx = w * 0.18F, cy = h * 0.3F, sh = h * 0.1F, hl = w * 0.62F
                    g.FillRectangle(metal, cx, cy - sh, hl, 2 * sh)
                    Using p As New Pen(Color.FromArgb(70, 74, 82), 1)
                        For tx = cx + hl * 0.35F To cx + hl - 2 Step Math.Max(2.5F, w * 0.03F)
                            g.DrawLine(p, tx, cy - sh, tx + 2, cy + sh)
                        Next
                    End Using
                    Dim hh = h * 0.2F
                    Select Case kind
                        Case HeadType.Countersunk
                            g.FillPolygon(dark, {New PointF(cx - h * 0.1F, cy - hh), New PointF(cx, cy - sh), New PointF(cx, cy + sh), New PointF(cx - h * 0.1F, cy + hh)})
                        Case HeadType.Button
                            g.FillPie(dark, cx - h * 0.14F, cy - hh, h * 0.28F, 2 * hh, 90, 180)
                        Case Else
                            g.FillRectangle(dark, cx - h * 0.16F, cy - hh * 0.9F, h * 0.16F, hh * 1.8F)
                    End Select
                End If
            End Using
            Dim cap = Screws.Standards(idx) & vbCrLf & Screws.HeadNames(idx)
            Using f = Ui.F(8.25F, If(chosen, FontStyle.Bold, FontStyle.Regular))
                TextRenderer.DrawText(g, cap, f, New Rectangle(0, CInt(h * 0.56F), w, CInt(h * 0.44F)), Color.FromArgb(40, 40, 44),
                                      TextFormatFlags.HorizontalCenter Or TextFormatFlags.Top)
            End Using
        End Sub


        Private Function Current(ByRef msg As String) As ScrewSpec
            Dim s = Screws.Parse(_size.Text, msg)
            If s Is Nothing Then Return Nothing
            If CInt(s.Finish) < 0 Then
                s.Finish = CType(_finish.SelectedIndex, ScrewFinish)
            ElseIf _finish.SelectedIndex <> CInt(s.Finish) Then
                _finish.SelectedIndex = CInt(s.Finish)
            End If
            s.Modelled = _modelled.Checked
            s.Head = _head
            msg = Screws.Check(s)
            If msg <> "" Then Return Nothing
            Return s
        End Function

        Private Sub UpdateInfo(sender As Object, e As EventArgs)
            Dim msg = ""
            Dim s = Current(msg)
            If s Is Nothing Then
                _info.Text = msg
                _info.ForeColor = Color.Firebrick
                _ok.Enabled = False
                Return
            End If
            _ok.Enabled = True
            _info.ForeColor = Color.DimGray
            Dim z = s.Size
            Dim txt As String
            If s.IsNut Then
                txt = String.Format(Globalization.CultureInfo.InvariantCulture,
                    "{0} nut: across flats {1}, height {2}, pitch {3}.", s.Designation, s.S, s.K, z.P)
            Else
                txt = String.Format(Globalization.CultureInfo.InvariantCulture,
                    "{0}: head Ø{1} × {2}, hex {3}, pitch {4}, thread {5:0.#} mm.", s.Designation, s.Dk, s.K, s.S, z.P, s.ThreadLength)
            End If
            Dim note = Screws.LengthNote(s)
            If note <> "" Then
                ' a special length is allowed (handy for 3D printing) - only said, not stopped
                txt = note & vbCrLf & txt
                _info.ForeColor = Color.FromArgb(&HB4, &H53, &H9)
            End If
            txt &= vbCrLf & If(ScrewBuilder.IsCurrent(s), "Already made – the saved part is used.", "New – it is made and saved once.")
            _info.Text = txt
        End Sub

        Private Sub OnOk(sender As Object, e As EventArgs)
            Dim msg = ""
            Spec = Current(msg)
            If Spec Is Nothing Then Return
            Quantity = If(_assembly, CInt(_qty.Value), 1)
            _settings.LastScrew = _size.Text.Trim()
            _settings.LastFinish = _finish.SelectedIndex
            _settings.Modelled = _modelled.Checked
            _settings.LastHead = CInt(_head)
            _settings.Save()
            DialogResult = DialogResult.OK
        End Sub
    End Class

End Namespace
