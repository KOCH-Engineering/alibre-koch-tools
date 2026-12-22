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

        Private ReadOnly _diam As New ComboBox
        Private ReadOnly _len As New ComboBox
        Private ReadOnly _lenLabel As New Label
        Private _hasLength As Boolean
        Private ReadOnly _finish As New ComboBox
        Private ReadOnly _modelled As New CheckBox
        Private ReadOnly _qty As New NumericUpDown
        Private ReadOnly _info As New Label
        Private ReadOnly _ok As New Button
        Private ReadOnly _settings As Settings = Settings.Load()
        Private ReadOnly _assembly As Boolean
        Private ReadOnly _tiles As New Collections.Generic.List(Of Panel)
        Private ReadOnly _title As New Label
        Private _head As HeadType = HeadType.SocketCap

        Public Sub New(session As Object)
            Try
                _assembly = session IsNot Nothing AndAlso CInt(session.SessionType) = 2
            Catch
            End Try
            Ui.Refresh(300)
            Text = "KOCH Tools – Screws and nuts"
            FormBorderStyle = FormBorderStyle.FixedDialog
            MaximizeBox = False : MinimizeBox = False : ShowInTaskbar = False
            StartPosition = FormStartPosition.CenterParent
            BackColor = Color.White
            Font = Ui.F(9)
            Dim w = Ui.Px(712), x = Ui.Px(16), lw = Ui.Px(110)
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
            ' only what the standard has can be chosen - no typing
            Controls.Add(New Label With {.Text = "Size", .AutoSize = True, .Location = New Point(x, y + Ui.Px(4))})
            _diam.DropDownStyle = ComboBoxStyle.DropDownList
            _diam.Font = Ui.F(10.5F)
            _diam.SetBounds(x + lw, y, Ui.Px(90), Ui.Px(26))
            Controls.Add(_diam)
            _lenLabel.Text = "Length (mm)" : _lenLabel.AutoSize = True
            _lenLabel.Location = New Point(x + lw + Ui.Px(110), y + Ui.Px(4))
            Controls.Add(_lenLabel)
            _len.DropDownStyle = ComboBoxStyle.DropDownList
            _len.Font = Ui.F(10.5F)
            _len.SetBounds(x + lw + Ui.Px(200), y, Ui.Px(80), Ui.Px(26))
            Controls.Add(_len)
            y += Ui.Px(38)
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

            AddHandler _diam.SelectedIndexChanged, Sub() FillLengths()
            AddHandler _len.SelectedIndexChanged, AddressOf UpdateInfo
            AddHandler _finish.SelectedIndexChanged, AddressOf UpdateInfo
            AddHandler _modelled.CheckedChanged, AddressOf UpdateInfo
            SelectHead(_head)
        End Sub

        Private Sub SelectHead(h As HeadType)
            _head = h
            _title.Text = Screws.HeadNames(CInt(h)) & Screws.Noun(h) & ", " & Screws.Standard(h)
            FillSizes()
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
                If kind = HeadType.HexNut OrElse kind = HeadType.SquareNut OrElse kind = HeadType.ThinHexNut Then
                    ' nut seen from the front, and from the side to show how thick it is (thin = ISO 4035 / DIN 562)
                    Dim cxN = w * 0.38F, cyN = h * 0.3F, rN = h * 0.21F
                    Dim thick = rN * If(kind = HeadType.HexNut, 0.85F, 0.5F)
                    g.FillRectangle(dark, w * 0.7F, cyN - rN * 0.9F, thick, rN * 1.8F)
                    If kind <> HeadType.SquareNut Then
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


        ''' <summary>The sizes of the chosen standard - the one chosen before stays chosen if it is there.</summary>
        Private Sub FillSizes()
            Dim want = If(_diam.SelectedItem IsNot Nothing, CStr(_diam.SelectedItem), LastPart(0))
            _diam.BeginUpdate()
            _diam.Items.Clear()
            For Each z In Screws.SizesFor(_head)
                _diam.Items.Add(z.Name)
            Next
            _diam.EndUpdate()
            Dim i = _diam.Items.IndexOf(want)
            If i < 0 Then i = Math.Max(0, _diam.Items.IndexOf("M3"))
            If _diam.Items.Count > 0 Then
                If _diam.SelectedIndex = i Then FillLengths() Else _diam.SelectedIndex = i
            End If
        End Sub

        Private Sub FillLengths()
            Dim want = If(_len.SelectedItem IsNot Nothing, CStr(_len.SelectedItem), LastPart(1))
            Dim size = CurrentSize()
            Dim lengths = If(size Is Nothing, New Collections.Generic.List(Of Double), Screws.LengthsFor(_head, size))
            Dim nut = (lengths.Count = 0)
            _hasLength = Not nut
            _len.Visible = Not nut : _lenLabel.Visible = Not nut
            _len.BeginUpdate()
            _len.Items.Clear()
            For Each l In lengths
                _len.Items.Add(l.ToString(Globalization.CultureInfo.InvariantCulture))
            Next
            _len.EndUpdate()
            If Not nut Then
                Dim i = _len.Items.IndexOf(want)
                If i < 0 Then
                    ' the nearest length the standard has
                    Dim w = 0.0
                    Double.TryParse(want, Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture, w)
                    i = 0
                    For j = 0 To lengths.Count - 1
                        If Math.Abs(lengths(j) - w) < Math.Abs(lengths(i) - w) Then i = j
                    Next
                End If
                If _len.SelectedIndex = i Then UpdateInfo(Nothing, EventArgs.Empty) Else _len.SelectedIndex = i
            Else
                UpdateInfo(Nothing, EventArgs.Empty)
            End If
        End Sub

        ''' <summary>"M3" and "25" from the last screw (settings), e.g. "M3x25".</summary>
        Private Function LastPart(i As Integer) As String
            Dim t = If(_settings.LastScrew, "").ToUpperInvariant().Split("X"c)
            If i = 0 Then Return t(0).Trim()
            Return If(t.Length > 1, t(1).Trim(), "")
        End Function

        Private Function CurrentSize() As ScrewSize
            If _diam.SelectedItem Is Nothing Then Return Nothing
            Return Array.Find(Screws.Sizes, Function(z) z.Name = CStr(_diam.SelectedItem))
        End Function

        Private Function Current(ByRef msg As String) As ScrewSpec
            msg = ""
            Dim size = CurrentSize()
            If size Is Nothing Then Return Nothing
            Dim s As New ScrewSpec With {.Size = size, .Head = _head, .Modelled = _modelled.Checked,
                                         .Finish = CType(Math.Max(0, _finish.SelectedIndex), ScrewFinish)}
            ' (not _len.Visible: that is False for every control until the window is on the screen)
            If _hasLength Then
                If _len.SelectedItem Is Nothing Then Return Nothing
                s.Length = Double.Parse(CStr(_len.SelectedItem), Globalization.CultureInfo.InvariantCulture)
            End If
            msg = Screws.Check(s)
            If msg <> "" Then Return Nothing
            Return s
        End Function

        Private Sub UpdateInfo(sender As Object, e As EventArgs)
            Dim msg = ""
            Dim s = Current(msg)
            If s Is Nothing Then
                _info.Text = msg
                _info.ForeColor = Color.DimGray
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
            Dim trade = Screws.TradeNote(s)
            If trade <> "" Then txt &= vbCrLf & trade
            txt &= vbCrLf & If(ScrewBuilder.IsCurrent(s), "Already made – the saved part is used.", "New – it is made and saved once.")
            _info.Text = txt
        End Sub

        Private Sub OnOk(sender As Object, e As EventArgs)
            Dim msg = ""
            Spec = Current(msg)
            If Spec Is Nothing Then Return
            Quantity = If(_assembly, CInt(_qty.Value), 1)
            _settings.LastScrew = Spec.Size.Name & If(Spec.IsNut, "", "x" & Spec.Length.ToString(Globalization.CultureInfo.InvariantCulture))
            _settings.LastFinish = _finish.SelectedIndex
            _settings.Modelled = _modelled.Checked
            _settings.LastHead = CInt(_head)
            _settings.Save()
            DialogResult = DialogResult.OK
        End Sub
    End Class

End Namespace
