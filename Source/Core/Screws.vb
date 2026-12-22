' KOCH Tools - screw sizes (ISO 4762 socket head cap screws, ISO 261/68-1 metric coarse thread)
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License

Imports System.Collections.Generic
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

    ''' <summary>The head - each is its own standard.</summary>
    Public Enum HeadType
        SocketCap = 0      ' ISO 4762
        Countersunk = 1    ' ISO 10642
        Button = 2         ' ISO 7380-1
        HexNut = 3         ' ISO 4032
        SquareNut = 4      ' DIN 562 (thin square nut)
    End Enum

    Public Enum ScrewFinish
        Black129 = 0      ' steel 12.9, black oxide
        StainlessA2 = 1
        StainlessA4 = 2
        Zinc88 = 3        ' steel 8.8, zinc plated
    End Enum

    Public Class ScrewSpec
        Public Size As ScrewSize
        Public Head As HeadType = HeadType.SocketCap
        Public Length As Double
        Public Finish As ScrewFinish = ScrewFinish.Black129
        Public Modelled As Boolean = True

        Public Shared ReadOnly FinishNames As String() = {"Steel 12.9, black", "Stainless A2", "Stainless A4", "Steel 8.8, zinc plated"}
        Public Shared ReadOnly FinishShort As String() = {"12.9", "A2", "A4", "8.8"}

        ''' <summary>"M3x25" - the length without ".0".</summary>
        Public ReadOnly Property Designation As String
            Get
                If IsNut Then Return Size.Name
                Return Size.Name & "x" & Length.ToString("0.##", CultureInfo.InvariantCulture)
            End Get
        End Property

        Public ReadOnly Property IsNut As Boolean
            Get
                Return Head = HeadType.HexNut OrElse Head = HeadType.SquareNut
            End Get
        End Property

        ''' <summary>The part (and file) name, e.g. "M3x25 ISO 4762 12.9".</summary>
        Public ReadOnly Property PartName As String
            Get
                Return Designation & " " & Screws.Standard(Head) & " " & FinishShort(Finish) & If(Modelled, "", " plain")
            End Get
        End Property

        ' head dimensions of the chosen standard (mm): head diameter, head height, hexagon socket, socket depth
        Public ReadOnly Property Dk As Double
            Get
                Return Screws.HeadDims(Head, Size)(0)
            End Get
        End Property
        Public ReadOnly Property K As Double
            Get
                Return Screws.HeadDims(Head, Size)(1)
            End Get
        End Property
        Public ReadOnly Property S As Double
            Get
                Return Screws.HeadDims(Head, Size)(2)
            End Get
        End Property
        Public ReadOnly Property T As Double
            Get
                Return Screws.HeadDims(Head, Size)(3)
            End Get
        End Property

        ''' <summary>Y of the top of the head: the countersunk head is flush at 0 (its length includes the head).</summary>
        Public ReadOnly Property HeadTop As Double
            Get
                Return If(Head = HeadType.Countersunk, 0, K)
            End Get
        End Property

        ''' <summary>Length of the thread from the tip. Short screws are threaded to the head (as in the standards);
        ''' button head screws (ISO 7380) are always threaded to the head.</summary>
        Public ReadOnly Property ThreadLength As Double
            Get
                Dim shank = If(Head = HeadType.Countersunk, Length - K, Length)
                If Head = HeadType.Button OrElse shank - Size.B < Size.D + 2 Then Return shank - Size.P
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

        Public Shared ReadOnly Standards As String() = {"ISO 4762", "ISO 10642", "ISO 7380", "ISO 4032", "DIN 562"}
        Public Shared ReadOnly HeadNames As String() = {"Socket head cap", "Countersunk", "Button head", "Hex nut", "Square nut"}
        ''' <summary>"screw" or "" - the name of the kind already says nut.</summary>
        Public Shared Function Noun(h As HeadType) As String
            Return If(h = HeadType.HexNut OrElse h = HeadType.SquareNut, "", " screw")
        End Function

        Public Shared Function Standard(h As HeadType) As String
            Return Standards(CInt(h))
        End Function

        '                                                          dk     k     s    t
        Private Shared ReadOnly Countersunk As New Dictionary(Of String, Double()) From {
            {"M3", {6.72, 1.86, 2, 1.1}}, {"M4", {8.96, 2.48, 2.5, 1.5}}, {"M5", {11.2, 3.1, 3, 1.9}},
            {"M6", {13.44, 3.72, 4, 2.2}}, {"M8", {17.92, 4.96, 5, 3}}, {"M10", {22.4, 6.2, 6, 3.6}},
            {"M12", {26.88, 7.44, 8, 4.3}}, {"M16", {33.6, 8.8, 10, 5.6}}, {"M20", {40.32, 10.16, 12, 6.9}}}
        Private Shared ReadOnly ButtonHead As New Dictionary(Of String, Double()) From {
            {"M3", {5.7, 1.65, 2, 1.04}}, {"M4", {7.6, 2.2, 2.5, 1.3}}, {"M5", {9.5, 2.75, 3, 1.56}},
            {"M6", {10.5, 3.3, 4, 2.08}}, {"M8", {14, 4.4, 5, 2.6}}, {"M10", {17.5, 5.5, 6, 3.12}},
            {"M12", {21, 6.6, 8, 4.16}}, {"M16", {28, 8.8, 10, 5.2}}}

        '                                                    s (across flats)   m (height)
        Private Shared ReadOnly HexNut As New Dictionary(Of String, Double()) From {
            {"M2", {4, 1.6}}, {"M2.5", {5, 2}}, {"M3", {5.5, 2.4}}, {"M4", {7, 3.2}}, {"M5", {8, 4.7}}, {"M6", {10, 5.2}},
            {"M8", {13, 6.8}}, {"M10", {16, 8.4}}, {"M12", {18, 10.8}}, {"M16", {24, 14.8}}, {"M20", {30, 18}}}
        Private Shared ReadOnly SquareNut As New Dictionary(Of String, Double()) From {
            {"M2", {4, 1.2}}, {"M2.5", {5, 1.6}}, {"M3", {5.5, 1.8}}, {"M4", {7, 2.2}}, {"M5", {8, 2.7}}, {"M6", {10, 3.2}},
            {"M8", {13, 4}}}

        ''' <summary>{dk, k, s, t} for the head, or Nothing when the standard has no such size.
        ''' For nuts: {s, m, s, 0} - width across flats and height.</summary>
        Public Shared Function HeadDims(h As HeadType, size As ScrewSize) As Double()
            Dim v As Double() = Nothing
            Select Case h
                Case HeadType.Countersunk : If Countersunk.TryGetValue(size.Name, v) Then Return v
                Case HeadType.Button : If ButtonHead.TryGetValue(size.Name, v) Then Return v
                Case HeadType.HexNut : If HexNut.TryGetValue(size.Name, v) Then Return {v(0), v(1), v(0), 0}
                Case HeadType.SquareNut : If SquareNut.TryGetValue(size.Name, v) Then Return {v(0), v(1), v(0), 0}
                Case Else : Return {size.Dk, size.K, size.S, size.T}
            End Select
            Return Nothing
        End Function

        ''' <summary>"" when the screw can be made, else why not.</summary>
        Public Shared Function Check(spec As ScrewSpec) As String
            If HeadDims(spec.Head, spec.Size) Is Nothing Then Return spec.Size.Name & " is not in " & Standard(spec.Head) & "."
            If spec.IsNut Then Return ""
            If spec.Length <= 0 Then Return "Write the size with its length, like " & spec.Size.Name & "x20."
            Dim shank = If(spec.Head = HeadType.Countersunk, spec.Length - spec.K, spec.Length)
            If shank < spec.Size.D Then Return "A length of " & spec.Length.ToString(CultureInfo.InvariantCulture) & " mm is too short for " & spec.Size.Name & " " & Standard(spec.Head) & "."
            Return ""
        End Function

        ''' <summary>Half section of the body (r, y in mm; head up, shank down to -L) for a revolve about the Y axis.
        ''' A point with 4 numbers {x, y, cx, cy} is reached by an arc about (cx, cy) from the point before it.</summary>
        Public Shared Function Profile(spec As ScrewSpec) As List(Of Double())
            Dim z = spec.Size
            Dim r = z.D / 2, rk = spec.Dk / 2, k = spec.K, L = spec.Length
            Dim c = Math.Round(0.6 * z.P, 3)                    ' chamfer at the tip, down to about the thread root
            Dim pts As New List(Of Double()) From {New Double() {0, -L}, New Double() {r - c, -L}, New Double() {r, -L + c}}
            Select Case spec.Head
                Case HeadType.Countersunk
                    ' 90° cone from the shank to the flush top
                    pts.Add(New Double() {r, -k}) : pts.Add(New Double() {rk, 0}) : pts.Add(New Double() {0, 0})
                Case HeadType.Button
                    ' short cylinder, then a dome (arc about a point on the axis) to the top
                    Dim e = Math.Round(0.15 * k, 3)
                    Dim yc = (rk * rk + e * e - k * k) / (2 * (e - k))
                    pts.Add(New Double() {r, 0}) : pts.Add(New Double() {rk, 0}) : pts.Add(New Double() {rk, e})
                    pts.Add(New Double() {0, k, 0, yc})
                Case Else
                    Dim e = Math.Round(0.06 * spec.Dk, 3)       ' edge of the head
                    pts.Add(New Double() {r, 0}) : pts.Add(New Double() {rk, 0}) : pts.Add(New Double() {rk, k - e})
                    pts.Add(New Double() {rk - e, k}) : pts.Add(New Double() {0, k})
            End Select
            Return pts
        End Function

        ''' <summary>"M3x25", "m3 x 25", "M3-25", "M2,5x8", "M3x25 A2" ... Nothing and a message when it is not understood.</summary>
        Public Shared Function Parse(text As String, ByRef message As String) As ScrewSpec
            message = ""
            Dim t = If(text, "").Trim().ToUpperInvariant().Replace(",", ".")
            Dim m = Regex.Match(t, "^M\s*(\d+(?:\.\d+)?)(?:\s*[X×\*\-/ ]\s*(\d+(?:\.\d+)?)\s*(?:MM)?)?\s*(A2|A4|8\.8|12\.9)?$")
            If Not m.Success Then
                message = "Write the size like M3x25 (thread diameter x length in mm) - for a nut just M3."
                Return Nothing
            End If
            Dim d = Double.Parse(m.Groups(1).Value, CultureInfo.InvariantCulture)
            Dim l = If(m.Groups(2).Success, Double.Parse(m.Groups(2).Value, CultureInfo.InvariantCulture), 0.0)
            Dim size As ScrewSize = Nothing
            For Each s In Sizes
                If Math.Abs(s.D - d) < 0.001 Then size = s
            Next
            If size Is Nothing Then
                message = "M" & m.Groups(1).Value & " is not in the table. Sizes: " & String.Join(", ", Array.ConvertAll(Sizes, Function(x) x.Name)) & "."
                Return Nothing
            End If
            If l <> 0 AndAlso (l < size.D * 1.5 OrElse l > 300) Then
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
