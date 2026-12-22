' KOCH Tools - "Dark Mode Deuteranopia": Alibre's Dark Mode with the colour swaps of its Deuteranopia/Protanopia palette
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License
'
' Alibre 29.1 keeps its six palettes (Gray, Blue, Dark Mode, Deuteranopia, Protanopia, Tritanopia) as DevExpress SVG
' palettes in its skin "Alibre Skin" (com.alibre.app.Client.registerColorPalette). They colour the icons only.
' Deuteranopia and Protanopia are the same there: green -> blue, red and orange -> olive, light green -> light yellow.
' This adds one more palette to the same list - Dark Mode's colours with those swaps, lighter for the dark background.
' It only adds: the user chooses it with Alibre's own palette button, so Alibre does everything that belongs to a switch.
' EXPERIMENTAL (Henrik 2026-12-22).

Option Strict Off

Imports System.Drawing
Imports System.Linq

Namespace KochTools

    Public NotInheritable Class DarkPalette
        Private Sub New()
        End Sub

        Public Const Name As String = "Dark Mode Deuteranopia"

        ' Dark Mode's colours that change - the swaps of Alibre's Deuteranopia palette, made lighter for a dark background
        Private Shared ReadOnly Swaps As String(,) = {
            {"BoldGreen", "#91A1CD"}, {"LightGreen", "#FFF999"},
            {"BoldRed", "#CDC14E"}, {"LightRed", "#CEC8A7"},
            {"BoldOrange", "#CDC14E"}, {"LightOrange", "#CEC8A7"}}

        Public Shared Sub Register()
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
                Dim dark = pals("Dark Mode"), deut = pals("Deuteranopia")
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
                    ' the input fields of dialogs keep Deuteranopia's own colours (they are light also in Dark Mode)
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
    End Class

End Namespace
