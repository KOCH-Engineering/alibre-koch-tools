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

        Public Sub New(session As Object)
            Try
                _assembly = session IsNot Nothing AndAlso CInt(session.SessionType) = 2
            Catch
            End Try
            Ui.Refresh(300)
            Text = "Screw – KOCH Tools"
            FormBorderStyle = FormBorderStyle.FixedDialog
            MaximizeBox = False : MinimizeBox = False : ShowInTaskbar = False
            StartPosition = FormStartPosition.CenterParent
            BackColor = Color.White
            Font = Ui.F(9)
            Dim w = Ui.Px(380), x = Ui.Px(16), lw = Ui.Px(110)

            Dim y = Ui.Px(14)
            Controls.Add(New Label With {.Text = "Socket head cap screw, ISO 4762", .Font = Ui.F(10.5F, FontStyle.Bold),
                                         .AutoSize = True, .Location = New Point(x, y)})
            y += Ui.Px(30)
            Controls.Add(New Label With {.Text = "Size", .AutoSize = True, .Location = New Point(x, y + Ui.Px(4))})
            _size.Text = _settings.LastScrew
            _size.Font = Ui.F(11)
            _size.SetBounds(x + lw, y, Ui.Px(120), Ui.Px(26))
            Controls.Add(_size)
            Controls.Add(New Label With {.Text = "e.g. M3x25", .ForeColor = Color.Gray, .AutoSize = True,
                                         .Location = New Point(x + lw + Ui.Px(128), y + Ui.Px(5))})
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
            _info.SetBounds(x, y, w - 2 * x, Ui.Px(48))
            Controls.Add(_info)
            y += Ui.Px(52)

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
            UpdateInfo(Nothing, EventArgs.Empty)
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
            Dim txt = String.Format(Globalization.CultureInfo.InvariantCulture,
                "{0}: head Ø{1} × {2}, hex {3}, pitch {4}, thread {5:0.#} mm.", s.Designation, z.Dk, z.K, z.S, z.P, s.ThreadLength)
            txt &= vbCrLf & If(IO.File.Exists(ScrewBuilder.FileFor(s)), "Already made – the saved part is used.", "New – it is made and saved once.")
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
            _settings.Save()
            DialogResult = DialogResult.OK
        End Sub
    End Class

End Namespace
