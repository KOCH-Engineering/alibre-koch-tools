' KOCH Tools - screw sizes (ISO 4762 socket head cap screws, ISO 261/68-1 metric coarse thread)
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License

Imports System.Globalization
Imports System.Text.RegularExpressions

Namespace KochTools

    ''' <summary>Nominal dimensions in mm (ISO 4762).</summary>
    Public Class ScrewSize
        Public Name As String      ' "M3"
        Public D As Double         ' thread diameter
        Public P As Double         ' pitch (coarse)
        Public Dk As Double        ' head diameter
        Public K As Double         ' head height
        Public S As Double         ' hexagon socket size (across flats)
        Public T As Double         ' socket depth
        Public B As Double         ' thread length (reference) for longer screws

        Public Sub New(name As String, d As Double, p As Double, dk As Double, k As Double, s As Double, t As Double, b As Double)
            Me.Name = name : Me.D = d : Me.P = p : Me.Dk = dk : Me.K = k : Me.S = s : Me.T = t : Me.B = b
        End Sub
    End Class

    Public Enum ScrewFinish
        Black129 = 0      ' steel 12.9, black oxide
        StainlessA2 = 1
        StainlessA4 = 2
        Zinc88 = 3        ' steel 8.8, zinc plated
    End Enum

    Public Class ScrewSpec
        Public Size As ScrewSize
        Public Length As Double
        Public Finish As ScrewFinish = ScrewFinish.Black129
        Public Modelled As Boolean = True

        Public Shared ReadOnly FinishNames As String() = {"Steel 12.9, black", "Stainless A2", "Stainless A4", "Steel 8.8, zinc plated"}
        Public Shared ReadOnly FinishShort As String() = {"12.9", "A2", "A4", "8.8"}

        ''' <summary>"M3x25" - the length without ".0".</summary>
        Public ReadOnly Property Designation As String
            Get
                Return Size.Name & "x" & Length.ToString("0.##", CultureInfo.InvariantCulture)
            End Get
        End Property

        ''' <summary>The part (and file) name, e.g. "M3x25 ISO 4762 12.9".</summary>
        Public ReadOnly Property PartName As String
            Get
                Return Designation & " ISO 4762 " & FinishShort(Finish) & If(Modelled, "", " plain")
            End Get
        End Property

        ''' <summary>Length of the thread from the tip. Short screws are threaded to the head (as in ISO 4762).</summary>
        Public ReadOnly Property ThreadLength As Double
            Get
                If Length - Size.B < Size.D + 2 Then Return Length - Size.P
                Return Size.B
            End Get
        End Property
    End Class

    Public NotInheritable Class Screws
        Private Sub New()
        End Sub

        '                                      d     P     dk    k     s     t     b
        Public Shared ReadOnly Sizes As ScrewSize() = {
            New ScrewSize("M2", 2, 0.4, 3.8, 2, 1.5, 1.0, 16),
            New ScrewSize("M2.5", 2.5, 0.45, 4.5, 2.5, 2, 1.1, 17),
            New ScrewSize("M3", 3, 0.5, 5.5, 3, 2.5, 1.3, 18),
            New ScrewSize("M4", 4, 0.7, 7, 4, 3, 2, 20),
            New ScrewSize("M5", 5, 0.8, 8.5, 5, 4, 2.5, 22),
            New ScrewSize("M6", 6, 1, 10, 6, 5, 3, 24),
            New ScrewSize("M8", 8, 1.25, 13, 8, 6, 4, 28),
            New ScrewSize("M10", 10, 1.5, 16, 10, 8, 5, 32),
            New ScrewSize("M12", 12, 1.75, 18, 12, 10, 6, 36),
            New ScrewSize("M16", 16, 2, 24, 16, 14, 8, 44),
            New ScrewSize("M20", 20, 2.5, 30, 20, 17, 10, 52)}

        ''' <summary>"M3x25", "m3 x 25", "M3-25", "M2,5x8", "M3x25 A2" ... Nothing and a message when it is not understood.</summary>
        Public Shared Function Parse(text As String, ByRef message As String) As ScrewSpec
            message = ""
            Dim t = If(text, "").Trim().ToUpperInvariant().Replace(",", ".")
            Dim m = Regex.Match(t, "^M\s*(\d+(?:\.\d+)?)\s*[X×\*\-/ ]\s*(\d+(?:\.\d+)?)\s*(?:MM)?\s*(A2|A4|8\.8|12\.9)?$")
            If Not m.Success Then
                message = "Write the size like M3x25 (thread diameter x length in mm)."
                Return Nothing
            End If
            Dim d = Double.Parse(m.Groups(1).Value, CultureInfo.InvariantCulture)
            Dim l = Double.Parse(m.Groups(2).Value, CultureInfo.InvariantCulture)
            Dim size As ScrewSize = Nothing
            For Each s In Sizes
                If Math.Abs(s.D - d) < 0.001 Then size = s
            Next
            If size Is Nothing Then
                message = "M" & m.Groups(1).Value & " is not in the table. Sizes: " & String.Join(", ", Array.ConvertAll(Sizes, Function(x) x.Name)) & "."
                Return Nothing
            End If
            If l < size.D * 1.5 OrElse l > 300 Then
                message = "A length of " & m.Groups(2).Value & " mm does not suit " & size.Name & "."
                Return Nothing
            End If
            Dim spec As New ScrewSpec With {.Size = size, .Length = l}
            Select Case m.Groups(3).Value
                Case "A2" : spec.Finish = ScrewFinish.StainlessA2
                Case "A4" : spec.Finish = ScrewFinish.StainlessA4
                Case "8.8" : spec.Finish = ScrewFinish.Zinc88
                Case "12.9" : spec.Finish = ScrewFinish.Black129
                Case Else : spec.Finish = CType(-1, ScrewFinish)   ' not given - the form keeps its choice
            End Select
            Return spec
        End Function
    End Class

End Namespace
