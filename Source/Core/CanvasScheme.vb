' KOCH Tools - 3D colours for weak colour vision: a new canvas colour scheme next to the user's own
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License
'
' Alibre keeps the 3D view's colours in canvas colour schemes (Options > Display > Color Scheme): 49 colours by number
' (com.alibre.utils.ColorScheme, e.g. 8 = highlight, 1 = rollover, 41/42/43 = sketch fully / magnitude / un-defined).
' The add-on does what that page does, with the same class (ColorSchemeMediator "DESIGN_COLOR_SCHEME_KEY"): it copies
' the current scheme - background, shading and the user's other colours stay - changes the colours that tell states
' apart, adds it as a new custom scheme and makes it the current one. The user's own schemes are not touched.
'
' Colours: Okabe & Ito's palette (made for colour-blind readers). Red-green weakness: states differ by blue against
' yellow/orange and by light against dark, never red against green. A fully defined sketch is never black: the
' model's edges are black, so a black sketch could not be seen (Henrik 2026-12-22) - dark blue (or white on dark). Blue-yellow weakness: by red against cyan/green.

Option Strict Off

Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq

Namespace KochTools

    Public NotInheritable Class CanvasScheme
        Private Sub New()
        End Sub

        Private Const ROLLOVER = 1, REFERENCE = 2, SKETCH = 3, HIGHLIGHT = 8, PREVIEW = 10, HINT = 17, INFERENCE = 18,
                      PRIMITIVE = 19, OTHER_REFERENCE = 29, SKETCH_INFERENCE = 40, FULLY_DEFINED = 41,
                      MAGNITUDE_DEFINED = 42, UNDEFINED = 43, LIVE_PREVIEW = 48

        ''' <summary>The colours per kind and background: number -> colour.</summary>
        Private Shared Function Colours(redGreen As Boolean, dark As Boolean) As Dictionary(Of Integer, String)
            If redGreen AndAlso dark Then
                Return New Dictionary(Of Integer, String) From {
                    {HIGHLIGHT, "#F0E442"}, {ROLLOVER, "#56B4E9"}, {FULLY_DEFINED, "#F2F2F2"}, {MAGNITUDE_DEFINED, "#CC79A7"},
                    {UNDEFINED, "#E69F00"}, {PRIMITIVE, "#E69F00"}, {SKETCH, "#E69F00"}, {REFERENCE, "#A0A0A0"}, {OTHER_REFERENCE, "#A0A0A0"},
                    {PREVIEW, "#56B4E9"}, {LIVE_PREVIEW, "#56B4E9"}, {INFERENCE, "#F0E442"}, {SKETCH_INFERENCE, "#F0E442"}, {HINT, "#F0E442"}}
            ElseIf redGreen Then
                Return New Dictionary(Of Integer, String) From {
                    {HIGHLIGHT, "#F0E442"}, {ROLLOVER, "#56B4E9"}, {FULLY_DEFINED, "#00447C"}, {MAGNITUDE_DEFINED, "#CC79A7"},
                    {UNDEFINED, "#D55E00"}, {PRIMITIVE, "#D55E00"}, {SKETCH, "#D55E00"}, {REFERENCE, "#7F7F7F"}, {OTHER_REFERENCE, "#7F7F7F"},
                    {PREVIEW, "#0072B2"}, {LIVE_PREVIEW, "#0072B2"}, {INFERENCE, "#E69F00"}, {SKETCH_INFERENCE, "#E69F00"}, {HINT, "#E69F00"}}
            ElseIf dark Then
                Return New Dictionary(Of Integer, String) From {
                    {HIGHLIGHT, "#FF5A5A"}, {ROLLOVER, "#4DD9D9"}, {FULLY_DEFINED, "#F2F2F2"}, {MAGNITUDE_DEFINED, "#9BE36D"},
                    {UNDEFINED, "#FF9ECF"}, {PRIMITIVE, "#FF9ECF"}, {SKETCH, "#FF9ECF"}, {REFERENCE, "#A0A0A0"}, {OTHER_REFERENCE, "#A0A0A0"},
                    {PREVIEW, "#4DD9D9"}, {LIVE_PREVIEW, "#4DD9D9"}, {INFERENCE, "#FF5A5A"}, {SKETCH_INFERENCE, "#FF5A5A"}, {HINT, "#FF5A5A"}}
            Else
                Return New Dictionary(Of Integer, String) From {
                    {HIGHLIGHT, "#C00000"}, {ROLLOVER, "#008B8B"}, {FULLY_DEFINED, "#004D40"}, {MAGNITUDE_DEFINED, "#2E8B57"},
                    {UNDEFINED, "#D0006F"}, {PRIMITIVE, "#D0006F"}, {SKETCH, "#D0006F"}, {REFERENCE, "#7F7F7F"}, {OTHER_REFERENCE, "#7F7F7F"},
                    {PREVIEW, "#008B8B"}, {LIVE_PREVIEW, "#008B8B"}, {INFERENCE, "#C00000"}, {SKETCH_INFERENCE, "#C00000"}, {HINT, "#C00000"}}
            End If
        End Function

        Private Shared Function FindType(fullName As String) As Type
            For Each a In AppDomain.CurrentDomain.GetAssemblies()
                Try
                    Dim t = a.GetType(fullName, False)
                    If t IsNot Nothing Then Return t
                Catch
                End Try
            Next
            Return Nothing
        End Function

        Private Shared Function CallOn(t As Type, target As Object, name As String, ParamArray args As Object()) As Object
            Dim m = t.GetMethods(Reflection.BindingFlags.Public Or Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance Or Reflection.BindingFlags.Static).
                      First(Function(x) x.Name = name AndAlso x.GetParameters().Length = args.Length)
            Return m.Invoke(If(m.IsStatic, Nothing, target), args)
        End Function

        ''' <summary>Makes the scheme for a palette name (Deuteranopia/Protanopia/Tritanopia) and chooses it.
        ''' Returns the scheme's name, or throws.</summary>
        Public Shared Function Make(paletteName As String) As String
            Dim redGreen = Not paletteName.Contains("Tritanopia")
            Dim medType = FindType("com.alibre.engineering.client.ColorSchemeMediator")
            Dim csType = FindType("com.alibre.utils.ColorScheme")
            If medType Is Nothing OrElse csType Is Nothing Then Throw New InvalidOperationException("Alibre's colour schemes were not found.")
            Dim med = Activator.CreateInstance(medType, New Object() {"DESIGN_COLOR_SCHEME_KEY"})
            Dim cur = CallOn(medType, med, "getCurrentColorScheme")
            Dim curName = CStr(CallOn(medType, med, "get_CurrentColorSchemeName"))
            Dim scheme = CallOn(csType, cur, "copy")
            Dim bg As Color = CallOn(csType, scheme, "convertColorIntToWFCColor", CInt(CallOn(csType, scheme, "getColor", 0)))
            Dim dark = (0.299 * bg.R + 0.587 * bg.G + 0.114 * bg.B) < 128
            For Each kv In Colours(redGreen, dark)
                CallOn(csType, scheme, "setColor", kv.Key, CInt(CallOn(csType, scheme, "convertWFCColorToColorInt", ColorTranslator.FromHtml(kv.Value))))
            Next
            Dim name = "KOCH " & If(redGreen, "red-green", "blue-yellow") & If(dark, " (dark)", " (light)")
            ' made again: the old one goes first (only one of that name)
            If CBool(CallOn(medType, med, "isSchemeNameInUse", name)) AndAlso Not CBool(CallOn(medType, med, "isDefaultScheme", name)) Then
                CallOn(medType, med, "setCurrentColorScheme", name)
                CallOn(medType, med, "removeCustomScheme")
            End If
            CallOn(medType, med, "addCustomScheme", name, scheme)
            CallOn(medType, med, "setCurrentColorScheme", name)
            CallOn(medType, med, "commitPendingChanges")
            Try
                Dim cc = FindType("com.alibre.client.ClientContext").GetProperty("Singleton").GetValue(Nothing)
                cc.saveUserProfile()
            Catch
            End Try
            Plugin.Log("Canvas scheme '" & name & "' made from '" & curName & "' (background " & ColorTranslator.ToHtml(bg) & ") and chosen")
            Return name
        End Function
    End Class

End Namespace
