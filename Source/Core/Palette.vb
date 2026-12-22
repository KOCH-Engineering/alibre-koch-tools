' KOCH Tools - colour palette helper: the colour maths for the test and reading which palette Alibre uses
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License
'
' The test shows three grey patches; one differs only along one cone axis (L = red, M = green, S = blue),
' so a weaker cone type shows as a missed difference on that axis. It gives a suggestion, never a diagnosis.

Imports System.Drawing
Imports System.IO
Imports System.Text

Namespace KochTools

    Public NotInheritable Class Palette
        Private Sub New()
        End Sub

        Public Shared ReadOnly Names As String() = {"Protanopia", "Deuteranopia", "Tritanopia"}   ' for L, M, S

        ' linear RGB <-> LMS (Viénot, Brettel & Mollon 1999)
        Private Shared ReadOnly ToLms As Double(,) = {{17.8824, 43.5161, 4.11935}, {3.45565, 27.1554, 3.86714}, {0.0299566, 0.184309, 1.46709}}
        Private Shared ReadOnly ToRgb As Double(,) = {{0.0809444479, -0.130504409, 0.116721066}, {-0.0102485335, 0.0540193266, -0.113614708}, {-0.000365296938, -0.00412161469, 0.693511405}}

        Public Shared ReadOnly Background As Color = Color.FromArgb(127, 127, 127)

        ''' <summary>Grey with one cone signal raised by level (0.04 = 4 %). axis: 0 = L, 1 = M, 2 = S.</summary>
        Public Shared Function Shifted(axis As Integer, level As Double) As Color
            Dim g = Lin(127 / 255.0)
            Dim rgb = {g, g, g}
            Dim lms(2) As Double
            For i = 0 To 2
                lms(i) = ToLms(i, 0) * rgb(0) + ToLms(i, 1) * rgb(1) + ToLms(i, 2) * rgb(2)
            Next
            lms(axis) *= 1 + level
            Dim o(2) As Integer
            For i = 0 To 2
                Dim v = ToRgb(i, 0) * lms(0) + ToRgb(i, 1) * lms(1) + ToRgb(i, 2) * lms(2)
                o(i) = CInt(Math.Round(Math.Max(0, Math.Min(1, Srgb(v))) * 255))
            Next
            Return Color.FromArgb(o(0), o(1), o(2))
        End Function

        Private Shared Function Lin(c As Double) As Double
            Return If(c <= 0.04045, c / 12.92, Math.Pow((c + 0.055) / 1.055, 2.4))
        End Function

        Private Shared Function Srgb(c As Double) As Double
            Return If(c <= 0.0031308, 12.92 * c, 1.055 * Math.Pow(c, 1 / 2.4) - 0.055)
        End Function

        ''' <summary>The palette to suggest from the right answers per axis (4 trials each), or "" when all are fine.</summary>
        Public Shared Function Suggest(score As Integer()) As String
            If score(0) >= 3 AndAlso score(1) >= 3 AndAlso score(2) >= 3 Then Return ""
            ' red and green are often weak together - then the weaker of the two decides
            If score(0) <= 1 AndAlso score(1) <= 1 Then Return If(score(1) < score(0), Names(1), Names(0))
            Dim weakest = 0
            For i = 1 To 2
                If score(i) < score(weakest) Then weakest = i
            Next
            Return Names(weakest)
        End Function

        ''' <summary>Switches Alibre to a palette now, the way its palette button does: Alibre's look is a DevExpress
        ''' skin with its own colour palettes, so the skin keeps its name and gets the palette. Returns "" or why not.
        ''' (Measured target: Alibre 29.1 registers the palettes in com.alibre.app.Client.registerColorPalette.)</summary>
        Public Shared Function Apply(name As String) As String
            Try
                Dim t As Type = Nothing
                For Each asm In AppDomain.CurrentDomain.GetAssemblies()
                    If Not asm.GetName().Name.StartsWith("DevExpress.Utils", StringComparison.OrdinalIgnoreCase) Then Continue For
                    t = asm.GetType("DevExpress.LookAndFeel.UserLookAndFeel")
                    If t IsNot Nothing Then Exit For
                Next
                If t Is Nothing Then Return "Alibre's look could not be found."
                Dim laf = t.GetProperty("Default", Reflection.BindingFlags.Public Or Reflection.BindingFlags.Static).GetValue(Nothing)
                Dim skin = CStr(t.GetProperty("SkinName").GetValue(laf))
                Dim before = ""
                Dim pp = t.GetProperty("ActiveSvgPaletteName")
                If pp IsNot Nothing Then before = CStr(pp.GetValue(laf))
                Dim m = t.GetMethod("SetSkinStyle", {GetType(String), GetType(String)})
                If m Is Nothing Then Return "Alibre's look cannot be changed from here."
                m.Invoke(laf, New Object() {skin, name})
                Dim after = If(pp IsNot Nothing, CStr(pp.GetValue(laf)), "?")
                Plugin.Log("Palette set: skin '" & skin & "', palette '" & before & "' -> '" & after & "'")
                If pp IsNot Nothing AndAlso Not String.Equals(after, name, StringComparison.OrdinalIgnoreCase) Then Return "Alibre kept its palette."
                Return ""
            Catch ex As Exception
                Plugin.Log("Setting the palette failed: " & ex.ToString())
                Return ex.Message
            End Try
        End Function

        ''' <summary>The palette Alibre uses now ("Dark Mode", "Protanopia" ...), read from Alibre's user profile; "" if unknown.
        ''' Only read - Alibre writes the file itself when it closes.</summary>
        Public Shared Function Current() As String
            Try
                Dim best As FileInfo = Nothing
                For Each root In {Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData}
                    Dim dir = Path.Combine(Environment.GetFolderPath(root), "Alibre Design")
                    If Not Directory.Exists(dir) Then Continue For
                    For Each f In Directory.GetFiles(dir, "User.NET.profile_*", SearchOption.AllDirectories)
                        Dim fi As New FileInfo(f)
                        If best Is Nothing OrElse fi.LastWriteTimeUtc > best.LastWriteTimeUtc Then best = fi
                    Next
                Next
                If best Is Nothing Then Return ""
                Dim data As Byte()
                Using fs As New FileStream(best.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                    ReDim data(CInt(fs.Length) - 1)
                    Dim n = 0
                    While n < data.Length
                        Dim r = fs.Read(data, n, data.Length - n)
                        If r <= 0 Then Exit While
                        n += r
                    End While
                End Using
                Return ValueAfter(data, "Alibre Skin Palette")
            Catch ex As Exception
                Plugin.Log("Reading Alibre's palette failed: " & ex.Message)
                Return ""
            End Try
        End Function

        ''' <summary>The string record that follows a key in a .NET binary-serialized file (0x06, id, 7-bit length, text).</summary>
        Friend Shared Function ValueAfter(data As Byte(), key As String) As String
            Dim k = Encoding.UTF8.GetBytes(key)
            For i = 0 To data.Length - k.Length - 1
                Dim hit = True
                For j = 0 To k.Length - 1
                    If data(i + j) <> k(j) Then hit = False : Exit For
                Next
                If Not hit Then Continue For
                Dim p = i + k.Length
                For q = p To Math.Min(p + 24, data.Length - 7)
                    If data(q) <> 6 Then Continue For
                    Dim pos = q + 5, len = 0, shift = 0
                    Do
                        Dim b = data(pos) : pos += 1
                        len = len Or ((b And &H7F) << shift) : shift += 7
                        If (b And &H80) = 0 Then Exit Do
                    Loop While shift < 35
                    If len > 0 AndAlso len < 64 AndAlso pos + len <= data.Length Then Return Encoding.UTF8.GetString(data, pos, len)
                Next
            Next
            Return ""
        End Function
    End Class

End Namespace
