' KOCH Tools - Dark Mode Deuteranopia / Protanopia / Tritanopia: Alibre's Dark Mode with the colour swaps of its
' colour-blind palettes
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License
'
' Alibre 29.1 keeps its six palettes (Gray, Blue, Dark Mode, Deuteranopia, Protanopia, Tritanopia) as DevExpress SVG
' palettes in its skin "Alibre Skin" (com.alibre.app.Client.registerColorPalette). They colour the icons only.
' Deuteranopia and Protanopia are the same there: green -> blue, red and orange -> olive, light green -> light yellow.
' This adds three more palettes to the same list - Dark Mode's colours with those swaps, lighter for the dark background.
' It only adds: the user chooses it with Alibre's own palette button, so Alibre does everything that belongs to a switch.
' EXPERIMENTAL (Henrik 2026-12-22).

Option Strict Off

Imports System.Drawing
Imports System.Linq

Namespace KochTools

    Public NotInheritable Class DarkPalette
        Private Sub New()
        End Sub

        ' Dark Mode's colours that change - the swaps of Alibre's own colour-blind palettes, made lighter for a dark
        ' background. Deuteranopia and Protanopia are the same in Alibre 29.1, so they are here too (both names, so the
        ' user finds the one he knows).
        Private Shared ReadOnly RedGreen As String(,) = {
            {"BoldGreen", "#91A1CD"}, {"LightGreen", "#FFF999"},
            {"BoldRed", "#CDC14E"}, {"LightRed", "#CEC8A7"},
            {"BoldOrange", "#CDC14E"}, {"LightOrange", "#CEC8A7"}}
        Private Shared ReadOnly BlueYellow As String(,) = {
            {"BoldYellow", "#F6A7B4"}, {"LightYellow", "#FFE5F2"},
            {"BoldBlue", "#59C1C8"}, {"LightBlue", "#C1EEFF"},
            {"BoldGreen", "#59C1C8"}, {"LightGreen", "#C1EEFF"},
            {"BoldRed", "#FF5959"}, {"LightRed", "#FFB1AA"},
            {"BoldOrange", "#F88A8D"}, {"LightOrange", "#F6A7B4"}}

        Public Shared Sub Register()
            Add("Dark Mode Deuteranopia", "Deuteranopia", RedGreen)
            Add("Dark Mode Protanopia", "Protanopia", RedGreen)
            Add("Dark Mode Tritanopia", "Tritanopia", BlueYellow)
        End Sub

        Private Shared Sub Add(Name As String, source As String, Swaps As String(,))
            Try
                Dim utils = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(Function(a) a.GetName().Name.StartsWith("DevExpress.Utils.v", StringComparison.OrdinalIgnoreCase) AndAlso Not a.GetName().Name.EndsWith(".UI"))
                If utils Is Nothing Then Plugin.Log("Dark palette: DevExpress not found") : Return
                Dim mgrType = utils.GetType("DevExpress.Skins.SkinManager")
                Dim mgr = mgrType.GetProperty("Default").GetValue(Nothing)
                Dim skin As Object = Nothing
                For Each c In mgr.Skins
                    If String.Equals(CStr(c.SkinName), "Alibre Skin", StringComparison.OrdinalIgnoreCase) Then skin = c.CommonSkin : Exit For
                Next
                If skin Is Nothing Then Plugin.Log("Dark palette: Alibre's skin not found") : Return
                Dim pals = skin.CustomSvgPalettes
                For Each k In pals.Keys
                    If String.Equals(CStr(k.Name), Name, StringComparison.OrdinalIgnoreCase) Then Return    ' already there
                Next
                Dim dark = pals("Dark Mode"), deut = pals(source)
                If dark Is Nothing Then Plugin.Log("Dark palette: 'Dark Mode' not found") : Return
                Dim colorType = utils.GetType("DevExpress.Utils.Svg.SvgColor")
                Dim mine = Activator.CreateInstance(utils.GetType("DevExpress.Utils.Svg.SvgPalette"))
                Dim changed = 0
                For Each col In dark.Colors
                    Dim nm = CStr(col.Name)
                    Dim value As Color = col.Value
                    For i = 0 To Swaps.GetLength(0) - 1
                        If Swaps(i, 0) = nm Then value = ColorTranslator.FromHtml(Swaps(i, 1)) : changed += 1
                    Next
                    ' the input fields of dialogs keep the colour-blind palette's own colours (they are light also in Dark Mode)
                    If nm.StartsWith("Dialog_Input_") AndAlso deut IsNot Nothing AndAlso deut(nm) IsNot Nothing Then value = deut(nm).Value
                    mine.Colors.Add(Activator.CreateInstance(colorType, New Object() {nm, value}))
                Next
                Dim maxIndex = -1
                For Each k In pals.Keys
                    maxIndex = Math.Max(maxIndex, CInt(k.Index))
                Next
                Dim key = Activator.CreateInstance(utils.GetType("DevExpress.Utils.Svg.SvgPaletteKey"), New Object() {maxIndex + 1, Name})
                pals.Add(key, mine)
                Plugin.Log("Dark palette: '" & Name & "' added to Alibre's palettes (" & changed & " colours swapped, index " & (maxIndex + 1) & ")")
            Catch ex As Exception
                Plugin.Log("Dark palette: " & ex.ToString())
            End Try
        End Sub

        ''' <summary>At Alibre's start: if the user's palette (saved by Alibre when it closed) is one of these, choose it again
        ''' now that it exists - Alibre looked for it before the add-on had added it and ended half-way (white texts on a
        ''' light ribbon). Only in the first two minutes after Alibre started, when no design is open yet.</summary>
        Public Shared Sub RestoreAtStart()
            Try
                Dim saved = Palette.Current()
                If Not saved.StartsWith("Dark Mode ", StringComparison.OrdinalIgnoreCase) OrElse saved = "Dark Mode" Then Return
                Dim up = DateTime.Now - Diagnostics.Process.GetCurrentProcess().StartTime
                If up.TotalMinutes > 2 Then
                    Plugin.Log("Dark palette: '" & saved & "' not chosen again - Alibre has run for " & CInt(up.TotalMinutes) & " min")
                    Return
                End If
                Dim why = Palette.Apply(saved)
                Plugin.Log("Dark palette: '" & saved & "' chosen again at start" & If(why = "", "", " - failed: " & why))
            Catch ex As Exception
                Plugin.Log("Dark palette at start: " & ex.Message)
            End Try
        End Sub
    End Class

End Namespace
