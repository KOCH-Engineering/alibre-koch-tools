' KOCH Tools - settings (%APPDATA%\KOCH Engineering\KochTools\settings.ini)
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License

Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO

Namespace KochTools

    Public Class Settings
        ''' <summary>Where the screws are saved - each size is made once and used again.</summary>
        Public Property ScrewFolder As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "KOCH Tools", "Screws")
        Public Property LastScrew As String = "M3x25"
        Public Property LastFinish As Integer = 0
        Public Property Modelled As Boolean = True
        Public Property LastHead As Integer = 0
        ''' <summary>The user's own canvas colour scheme the KOCH schemes were made from.</summary>
        Public Property UserCanvasScheme As String = ""

        Public Shared ReadOnly Property Folder As String
            Get
                Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KOCH Engineering", "KochTools")
            End Get
        End Property

        Private Shared ReadOnly Property FilePath As String
            Get
                Return Path.Combine(Folder, "settings.ini")
            End Get
        End Property

        Public Shared Function Load() As Settings
            Dim s As New Settings()
            Try
                If Not File.Exists(FilePath) Then Return s
                Dim d As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                For Each line In File.ReadAllLines(FilePath)
                    Dim i = line.IndexOf("="c)
                    If i > 0 Then d(line.Substring(0, i).Trim()) = line.Substring(i + 1).Trim()
                Next
                Dim v As String = Nothing
                If d.TryGetValue("ScrewFolder", v) AndAlso v <> "" Then s.ScrewFolder = v
                If d.TryGetValue("LastScrew", v) AndAlso v <> "" Then s.LastScrew = v
                If d.TryGetValue("LastFinish", v) Then Integer.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, s.LastFinish)
                If d.TryGetValue("Modelled", v) Then s.Modelled = (v = "1")
                If d.TryGetValue("UserCanvasScheme", v) Then s.UserCanvasScheme = v
                If d.TryGetValue("LastHead", v) Then Integer.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, s.LastHead)
            Catch ex As Exception
                Plugin.Log("Reading settings failed: " & ex.Message)
            End Try
            Return s
        End Function

        Public Sub Save()
            Try
                Directory.CreateDirectory(Folder)
                File.WriteAllLines(FilePath, {
                    "ScrewFolder=" & ScrewFolder,
                    "LastScrew=" & LastScrew,
                    "LastFinish=" & LastFinish.ToString(CultureInfo.InvariantCulture),
                    "Modelled=" & If(Modelled, "1", "0"),
                    "LastHead=" & LastHead.ToString(CultureInfo.InvariantCulture),
                    "UserCanvasScheme=" & UserCanvasScheme})
            Catch ex As Exception
                Plugin.Log("Saving settings failed: " & ex.Message)
            End Try
        End Sub
    End Class

End Namespace
