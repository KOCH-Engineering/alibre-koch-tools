' KOCH Tools - builds a hexagon socket screw (ISO 4762, 10642, 7380) in Alibre Design, the way a user would:
' a revolved body, a hexagon socket cut and a helical cut for the thread (ISO 68-1 profile).
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License
'
' AlibreX works in centimetres, so every length in mm is multiplied by U. Each step is measured (volume and
' centre of gravity), so a step that went the wrong way is undone and tried the other way.

Option Strict Off

Imports System.Collections.Generic
Imports System.IO
Imports System.Windows.Forms

Namespace KochTools

    Public NotInheritable Class ScrewBuilder
        Private Sub New()
        End Sub

        Private Const U As Double = 0.1          ' mm -> cm
        Private Const AD_ASSEMBLY As Integer = 2
        Private Const AD_TO_DEPTH As Integer = 0
        Private Const AD_MID_PLANE As Integer = 1
        Private Const AD_ALONG_NORMAL As Integer = 0
        Private Const AD_HEIGHT_PITCH As Integer = 1
        Private Const AD_CONSTANT As Integer = 0
        Private Const AD_NATURAL As Integer = 0
        Private Const AD_HIGH As Integer = 2
        ''' <summary>Clockwise = True gives a right-hand thread here (False made a left-hand one - seen in Alibre 29).</summary>
        Private Const RightHand As Boolean = True

        ''' <summary>A saved screw from an older generation is made again by itself, instead of being used.
        ''' RULE: raise this only for a real error in the screw itself (2 = left-hand thread made right-hand, 3 = hex nut without its 30° chamfers) - never
        ''' for small things. Assemblies on the Windows file system use the screw file directly, so they all get the
        ''' new screw, and constraints on the rebuilt faces may have to be set again. Say so in the release notes.</summary>
        Public Const Generation As Integer = 3

        Private Shared Function IndexFile() As String
            Return Path.Combine(Settings.Load().ScrewFolder, "koch-tools-screws.ini")
        End Function

        ''' <summary>True when the saved screw exists and was made by this build.</summary>
        Public Shared Function IsCurrent(spec As ScrewSpec) As Boolean
            Dim file = FileFor(spec)
            If Not IO.File.Exists(file) Then Return False
            Try
                Dim key = Path.GetFileName(file) & "="
                For Each l In IO.File.ReadAllLines(IndexFile())
                    If l.StartsWith(key, StringComparison.OrdinalIgnoreCase) Then Return l.Substring(key.Length).Trim() = Generation.ToString()
                Next
            Catch
            End Try
            Return False
        End Function

        Private Shared Sub Remember(file As String)
            Try
                Dim idx = IndexFile()
                Dim key = Path.GetFileName(file) & "="
                Dim lines As New List(Of String)
                If IO.File.Exists(idx) Then lines.AddRange(IO.File.ReadAllLines(idx))
                lines.RemoveAll(Function(l) l.StartsWith(key, StringComparison.OrdinalIgnoreCase))
                lines.Add(key & Generation)
                IO.File.WriteAllLines(idx, lines)
            Catch ex As Exception
                Plugin.Log("Screw index: " & ex.Message)
            End Try
        End Sub

        ''' <summary>The file a screw is kept in - made once, used again every time after.</summary>
        Public Shared Function FileFor(spec As ScrewSpec) As String
            Return Path.Combine(Settings.Load().ScrewFolder, spec.PartName & ".AD_PRT")
        End Function

        ''' <summary>Opens the screw, or puts it into the open assembly (quantity times, all of the same part file).</summary>
        Public Shared Sub Place(owner As IWin32Window, root As Object, session As Object, spec As ScrewSpec, quantity As Integer)
            Dim file = FileFor(spec)
            Dim isAssembly = False
            Try
                isAssembly = session IsNot Nothing AndAlso CInt(session.SessionType) = AD_ASSEMBLY
            Catch
            End Try
            Dim sw = Diagnostics.Stopwatch.StartNew()
            Cursor.Current = Cursors.WaitCursor
            ' the wait window stays until Alibre has finished showing the screw in the assembly (see BusyForm)
            Dim busy As BusyForm = Nothing
            Try
                If Not IsCurrent(spec) Then
                    Directory.CreateDirectory(Path.GetDirectoryName(file))
                    If IO.File.Exists(file) Then
                        ' made by an older build - made again (assemblies that use it keep their own copy)
                        IO.File.Delete(file)
                        Plugin.Log("Screw " & spec.PartName & " was made by an older build - making it again")
                    End If
                    ' made in its own window, saved - and in an assembly closed again and inserted
                    Dim part As Object = Nothing
                    busy = New BusyForm(owner, "Making " & spec.PartName & " …",
                                        "The first time a size is made takes a few seconds - please wait." & vbCrLf &
                                        "After that it is used again at once.")
                    If True Then
                        ' always in its own window: out of sight, Alibre's helical cut fails (measured on Alibre 29.1)
                        If part Is Nothing Then part = Build(root, spec, True)
                        busy.Bring()
                        SaveTo(part, file, spec.PartName)
                        If isAssembly Then
                            busy.WaitForGone = spec.PartName & " - "     ' its window title: "M3x25 ISO 4762 A2 - Alibre Design ..."
                            part.Close(False)
                        End If
                    End If
                    If IO.File.Exists(file) Then Remember(file)
                    Plugin.Log("Screw " & spec.PartName & " made in " & sw.ElapsedMilliseconds & " ms and saved")
                    If Not isAssembly Then Return
                Else
                    Plugin.Log("Screw " & spec.PartName & " already made - using the saved part")
                    If Not isAssembly Then
                        root.OpenFileEx(file, True)
                        Return
                    End If
                End If

                ' into the assembly: all copies are occurrences of the same part file, side by side along X
                If busy Is Nothing Then busy = New BusyForm(owner, "Inserting " & spec.PartName & " …", "One moment.")
                Dim occs = session.RootOccurrence.Occurrences
                Dim gf = session.GeometryFactory
                Dim gap = (spec.Dk + 2) * U
                For i = 0 To quantity - 1
                    Dim tr = gf.CreateTranslationTransformByXYZ(i * gap, 0.0, 0.0)
                    Dim f As Object = file
                    occs.Add(f, tr)
                Next
                Plugin.Log("Inserted " & quantity & " x " & spec.PartName & " into the assembly")
            Catch ex As Exception
                Plugin.Log("Screw " & spec.PartName & " failed: " & ex.ToString())
                If busy IsNot Nothing Then busy.Dispose() : busy = Nothing
                MessageBox.Show(owner, "The screw could not be made:" & vbCrLf & ex.Message & vbCrLf & vbCrLf &
                                "About… > Report a problem sends the log to KOCH Engineering.", Plugin.Title,
                                MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Finally
                Cursor.Current = Cursors.Default
                If busy IsNot Nothing Then busy.Dispose()
            End Try
        End Sub

        ''' <summary>Saves the new part as a file. With the Alibre Vault in use, SaveAs into a Windows folder is refused
        ''' ("use SaveAll to transition") - then SaveAll into the folder does it.</summary>
        Private Shared Sub SaveTo(part As Object, file As String, name As String)
            Dim folder = Path.GetDirectoryName(file)
            Try
                Dim dest As Object = folder
                part.SaveAs(dest, name)
            Catch ex As Exception
                Plugin.Log("SaveAs: " & ex.Message & " - trying SaveAll")
                part.SaveAll(folder)
            End Try
            If Not IO.File.Exists(file) Then
                Dim made = Directory.GetFiles(folder, name & "*.AD_PRT")
                Plugin.Log("Saved, but not as " & Path.GetFileName(file) & " - in the folder: " & String.Join(", ", Array.ConvertAll(made, Function(f) Path.GetFileName(f))))
            End If
        End Sub

        ' ---------------------------------------------------------------- the part

        Private Shared Function Build(root As Object, spec As ScrewSpec, openEditor As Boolean) As Object
            Dim part = root.CreateEmptyPartEx(spec.PartName, False, openEditor)
            Try
                Make(root, part, spec)
            Catch
                ' a half-made screw is not left open (nothing was saved)
                Try
                    part.Close(False)
                Catch
                End Try
                Throw
            End Try
            Return part
        End Function

        Private Shared Sub Make(root As Object, part As Object, spec As ScrewSpec)
            Dim z = spec.Size
            Dim xy = Plane(part, "XY")
            Dim zx = Plane(part, "ZX")
            Dim yAxis = Axis(part, "Y")

            If spec.IsNut Then
                NutBody(part, zx, xy, yAxis, spec)
                If spec.Modelled Then Thread(part, xy, yAxis, spec)
                Finish(root, part, spec)
                Return
            End If

            ' 1. body: half section revolved about the Y axis (head up, shank down to -L)
            Dim pts = Screws.Profile(spec)
            Dim expect = RevolvedVolume(pts)
            Dim body As Object = Nothing
            Dim sk As Object = Nothing
            ' an arc may come out the other way round in Alibre - then the sketch is drawn again with it turned
            For Each swapArcs In {False, True}
                If swapArcs AndAlso Not pts.Exists(Function(q) q.Length = 4) Then Exit For
                sk = part.Sketches.AddSketch(Nothing, xy, "Body profile")
                Polygon(sk, pts, swapArcs)
                For Each angle In New Object() {2 * Math.PI, 360.0}
                    Try
                        body = part.Features.AddRevolvedBoss(sk, Nothing, yAxis, angle, "Body")
                        Dim v = Volume(part)
                        Plugin.Log(String.Format(Globalization.CultureInfo.InvariantCulture, "Revolve {0}{4}: volume {1:0.00000}, expected {2:0.00000} cm³, error={3}", angle, v, expect, body.HasError, If(swapArcs, " (arc turned)", "")))
                        If Not body.HasError AndAlso v > expect * 0.95 AndAlso v < expect * 1.05 Then Exit For
                        body.Delete()
                    Catch ex As Exception
                        Plugin.Log("Revolve with " & angle.ToString() & ": " & ex.Message)
                    End Try
                    body = Nothing
                Next
                If body IsNot Nothing Then Exit For
                Try
                    sk.Delete()
                Catch
                End Try
            Next
            If body Is Nothing Then Throw New InvalidOperationException("The body could not be revolved.")

            ' 2. hexagon socket: cut from the top of the head, as deep as t (mid plane, so the side does not matter)
            Dim top = part.DesignPlanes.CreateAtOffsetToPlane(Nothing, zx, spec.HeadTop * U, "Head top")
            Dim sk2 = part.Sketches.AddSketch(Nothing, top, "Socket")
            Dim rs = spec.S / Math.Sqrt(3)                         ' corner radius of the hexagon
            Dim hex As New List(Of Double())
            For i = 0 To 5
                Dim a = Math.PI / 6 + i * Math.PI / 3
                hex.Add(New Double() {rs * Math.Cos(a), rs * Math.Sin(a)})
            Next
            Polygon(sk2, hex)
            Dim cgBefore = CgY(part)
            Dim sock = part.Features.AddExtrudedCutout(sk2, 2 * spec.T * U, AD_MID_PLANE, Nothing, Nothing, 0.0, AD_ALONG_NORMAL,
                                                       Nothing, Nothing, False, 0.0, False, "Hexagon socket", "", "")
            ' removing from the head moves the centre of gravity down - if it went up, the plane was on the other side
            If CgY(part) > cgBefore Then
                sock.Delete() : top.Delete()
                top = part.DesignPlanes.CreateAtOffsetToPlane(Nothing, zx, -spec.HeadTop * U, "Head top")
                sk2 = part.Sketches.AddSketch(Nothing, top, "Socket")
                Polygon(sk2, hex)
                part.Features.AddExtrudedCutout(sk2, 2 * spec.T * U, AD_MID_PLANE, Nothing, Nothing, 0.0, AD_ALONG_NORMAL,
                                                Nothing, Nothing, False, 0.0, False, "Hexagon socket", "", "")
                Plugin.Log("Socket: plane offset the other way")
            End If

            ' 3. thread: ISO 68-1 profile cut along a helix from the tip towards the head
            If spec.Modelled Then Thread(part, xy, yAxis, spec)

            Finish(root, part, spec)
        End Sub

        ''' <summary>Nut: the hexagon (or square) with the hole at the thread's minor diameter, extruded about the ZX plane.</summary>
        Private Shared Sub NutBody(part As Object, zx As Object, xy As Object, yAxis As Object, spec As ScrewSpec)
            Dim z = spec.Size
            Dim sAf = spec.S, m = spec.K
            Dim rMin = (z.D - 1.0825 * z.P) / 2                  ' minor diameter D1 of the nut thread
            If Not spec.Modelled Then rMin = z.D / 2             ' plain: a hole at the nominal size
            Dim outline As New List(Of Double())
            Dim area As Double
            If spec.Head = HeadType.SquareNut Then
                Dim a = sAf / 2
                outline.AddRange({New Double() {-a, -a}, New Double() {a, -a}, New Double() {a, a}, New Double() {-a, a}})
                area = sAf * sAf
            Else
                Dim rc = sAf / Math.Sqrt(3)                      ' corner radius of the hexagon
                For i = 0 To 5
                    Dim ang = i * Math.PI / 3
                    outline.Add(New Double() {rc * Math.Cos(ang), rc * Math.Sin(ang)})
                Next
                area = Math.Sqrt(3) / 2 * sAf * sAf
            End If
            Dim sk = part.Sketches.AddSketch(Nothing, zx, "Nut")
            Polygon(sk, outline)
            sk.BeginChange()
            Try
                sk.Figures.AddCircle(0.0, 0.0, rMin * U)
            Finally
                sk.EndChange()
            End Try
            Dim body = part.Features.AddExtrudedBoss(sk, m * U, AD_MID_PLANE, Nothing, Nothing, 0.0, AD_ALONG_NORMAL,
                                                     Nothing, Nothing, False, 0.0, False, "Body", "", "")
            Dim expect = (area - Math.PI * rMin * rMin) * m * U * U * U
            Plugin.Log(String.Format(Globalization.CultureInfo.InvariantCulture, "Nut body: volume {0:0.00000}, expected {1:0.00000} cm³, error={2}",
                                     Volume(part), expect, body.HasError))
            ' ISO 4032: the corners are turned off at 30° on both faces, and the hole is countersunk (90°) on both faces
            If spec.Head = HeadType.HexNut OrElse spec.Head = HeadType.ThinHexNut Then
                Dim rw = 0.95 * sAf / 2                          ' the chamfer circle on the face
                Dim rc = sAf / Math.Sqrt(3) + 0.2                ' a little beyond the corners
                Dim drop = (rc - rw) * Math.Tan(Math.PI / 6)
                Dim rCs = Math.Min(z.D / 2 * 1.08, rw - 0.3)     ' countersink of the hole
                Dim h = m / 2
                Dim sk2 = part.Sketches.AddSketch(Nothing, xy, "Chamfers")
                For Each sgn In {1.0, -1.0}
                    Polygon(sk2, New List(Of Double()) From {New Double() {rw, sgn * h}, New Double() {rc, sgn * (h + 0.1)},
                                                             New Double() {rc, sgn * (h - drop)}})
                    Polygon(sk2, New List(Of Double()) From {New Double() {rMin - 0.05, sgn * (h + 0.1)}, New Double() {rCs + 0.1, sgn * (h + 0.1)},
                                                             New Double() {rMin - 0.05, sgn * (h - (rCs - rMin) - 0.05)}})
                Next
                Dim before = Volume(part)
                Try
                    Dim ch = part.Features.AddRevolvedCutout(sk2, Nothing, yAxis, 2 * Math.PI, "Chamfers")
                    Plugin.Log(String.Format(Globalization.CultureInfo.InvariantCulture, "Nut chamfers: removed {0:0.00000} cm³, error={1}",
                                             before - Volume(part), ch.HasError))
                Catch ex As Exception
                    Plugin.Log("Nut chamfers: " & ex.Message)
                End Try
            End If
        End Sub

        Private Shared Sub Thread(part As Object, xy As Object, yAxis As Object, spec As ScrewSpec)
            Dim z = spec.Size
            Dim p = z.P, r = z.D / 2
            Dim tan30 = Math.Tan(Math.PI / 6)
            Dim prof As List(Of Double())
            Dim y0, lenThread, expect As Double
            If spec.IsNut Then
                ' internal thread: the groove has the bolt's tooth shape - P/8 wide at the major diameter,
                ' wider towards the hole; it starts inside the hole and goes through the whole nut
                Dim rMin = (z.D - 1.0825 * p) / 2, hIn = r - rMin
                Dim rIn = rMin - 0.1 * p, rOutN = r + 0.03 * p
                Dim wMaj = 0.125 * p - 2 * tan30 * 0.03 * p
                Dim wIn = 0.125 * p + 2 * tan30 * (r - rIn)
                Dim m = spec.K
                y0 = -m / 2 - 0.5 * p
                prof = New List(Of Double()) From {
                    New Double() {rIn, y0 - wIn / 2}, New Double() {rOutN, y0 - wMaj / 2},
                    New Double() {rOutN, y0 + wMaj / 2}, New Double() {rIn, y0 + wIn / 2}}
                lenThread = m + p
                Dim areaIn = (0.125 * p + 0.125 * p + 2 * tan30 * hIn) / 2 * hIn
                expect = areaIn * 2 * Math.PI * (rMin + hIn / 2) * (m / p) * U * U * U
            Else
                Dim h3 = 0.61343 * p                                 ' depth of the external thread
                Dim rRoot = r - h3, rOut = r + 0.15 * p
                Dim wRoot = 0.875 * p - 2 * tan30 * h3               ' groove width at the root (about P/6)
                Dim wOut = 0.875 * p + 2 * tan30 * 0.15 * p          ' and outside the screw (still less than P)
                y0 = -spec.Length - 0.5 * p                          ' starts just below the tip
                prof = New List(Of Double()) From {
                    New Double() {rRoot, y0 - wRoot / 2}, New Double() {rOut, y0 - wOut / 2},
                    New Double() {rOut, y0 + wOut / 2}, New Double() {rRoot, y0 + wRoot / 2}}
                lenThread = spec.ThreadLength
                ' material the groove takes away: area inside the screw x path length (to see the cut really happened)
                Dim area = (0.875 * p + wRoot) / 2 * h3
                expect = area * 2 * Math.PI * (r - h3 / 2) * (lenThread / p) * U * U * U
            End If
            Dim height = (lenThread + p) * U
            Dim turns = height / (p * U)

            ' Alibre's API documents little about this call, so a few ways are tried and each one is logged:
            ' axis = a reference line in the profile sketch or the part's Y axis; optional values given or left empty
            Dim name = "Thread " & z.Name & "x" & p.ToString(Globalization.CultureInfo.InvariantCulture)
            Dim stackLogged = False
            For Each axisMode In {0, 1}
                For Each empty In {False, True}
                    For Each parallel In {True, False}
                        For Each reverse In {False, True}
                            Dim sk = part.Sketches.AddSketch(Nothing, xy, "Thread profile")
                            Polygon(sk, prof)
                            Dim axisObj As Object = yAxis
                            If axisMode = 0 Then
                                sk.BeginChange()
                                Try
                                    axisObj = sk.Figures.AddLine(0.0, (y0 - p) * U, 0.0, (y0 + lenThread + 2 * p) * U)
                                    axisObj.IsReference = True
                                Finally
                                    sk.EndChange()
                                End Try
                            End If
                            Dim before = Volume(part)
                            Dim f As Object = Nothing
                            Dim what = String.Format("axis={0} empty={1} parallel={2} reverse={3} clockwise={4}",
                                                     If(axisMode = 0, "sketch line", "Y axis"), empty, parallel, reverse, RightHand)
                            Try
                                If empty Then
                                    f = part.Features.AddHelicalCutout(sk, parallel, axisObj, AD_HEIGHT_PITCH, RightHand, reverse,
                                                                       height, p * U, turns, AD_CONSTANT, Nothing, Nothing, Nothing,
                                                                       AD_NATURAL, Nothing, Nothing, AD_NATURAL, Nothing, Nothing,
                                                                       name, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing)
                                Else
                                    f = part.Features.AddHelicalCutout(sk, parallel, axisObj, AD_HEIGHT_PITCH, RightHand, reverse,
                                                                       height, p * U, turns, AD_CONSTANT, 1.0, p * U, 0.0,
                                                                       AD_NATURAL, 0.0, 0.0, AD_NATURAL, 0.0, 0.0,
                                                                       name, "", "", "", "", "", "", "", "", "")
                                End If
                                Dim removed = before - Volume(part)
                                Plugin.Log(String.Format(Globalization.CultureInfo.InvariantCulture,
                                           "Thread {0}: removed {1:0.00000} (expected {2:0.00000} cm³), error={3}", what, removed, expect, f.HasError))
                                If Not f.HasError AndAlso removed > expect * 0.6 Then Return
                                f.Delete()
                            Catch ex As Exception
                                Dim msg = If(stackLogged, ex.Message, ex.ToString())
                                If ex.InnerException IsNot Nothing Then msg &= " | inner: " & ex.InnerException.ToString()
                                Plugin.Log("Thread " & what & ": " & If(msg.Length > 1500, msg.Substring(0, 1500), msg))
                                stackLogged = True
                                Try
                                    If f IsNot Nothing Then f.Delete()
                                Catch
                                End Try
                            End Try
                            Try
                                sk.Delete()
                            Catch
                            End Try
                        Next
                    Next
                Next
            Next
            Throw New InvalidOperationException("The thread could not be cut.")
        End Sub

        ''' <summary>Material, colour and properties.</summary>
        Private Shared Sub Finish(root As Object, part As Object, spec As ScrewSpec)
            Dim rgb As Integer(), refl As Integer, want As String()
            Select Case spec.Finish
                Case ScrewFinish.StainlessA2, ScrewFinish.StainlessA4
                    rgb = {178, 180, 184} : refl = 70 : want = {"stainless", "steel"}
                Case ScrewFinish.Zinc88
                    rgb = {196, 202, 210} : refl = 75 : want = {"steel, mild", "mild steel", "steel"}
                Case Else
                    rgb = {36, 36, 38} : refl = 25 : want = {"alloy steel", "steel, alloy", "steel"}
            End Select
            Try
                part.Color = rgb(0) Or (rgb(1) << 8) Or (rgb(2) << 16)
                part.Reflectivity = refl
            Catch ex As Exception
                Plugin.Log("Colour: " & ex.Message)
            End Try
            Try
                Dim props = part.DesignProperties
                props.Description = Screws.HeadNames(CInt(spec.Head)) & Screws.Noun(spec.Head) & " " & Screws.Standard(spec.Head) & " " & spec.Designation & " " & ScrewSpec.FinishNames(spec.Finish)
                props.Number = spec.Designation
                Dim names As New List(Of String)
                For Each m In Items(root.Materials)
                    names.Add(CStr(m.Name))
                Next
                Dim pick = ""
                For Each w In want
                    pick = names.Find(Function(n) n.ToLowerInvariant().Contains(w))
                    If pick IsNot Nothing Then Exit For
                Next
                If Not String.IsNullOrEmpty(pick) Then
                    props.Material = pick
                    Plugin.Log("Material: " & pick)
                Else
                    Plugin.Log("No steel among the " & names.Count & " materials: " & String.Join("; ", names.GetRange(0, Math.Min(40, names.Count))))
                End If
            Catch ex As Exception
                Plugin.Log("Material: " & ex.Message)
            End Try
        End Sub

        ' ---------------------------------------------------------------- helpers

        Private Shared Function Plane(part As Object, key As String) As Object
            For Each p In Items(part.DesignPlanes)
                Dim n = CStr(p.Name).ToUpperInvariant().Replace("-", "").Replace(" ", "")
                If n.StartsWith(key & "PLANE") OrElse n = key Then Return p
            Next
            Throw New InvalidOperationException("The " & key & " plane was not found among: " & String.Join(", ", Items(part.DesignPlanes).ConvertAll(Function(x) CStr(x.Name))))
        End Function

        Private Shared Function Axis(part As Object, key As String) As Object
            For Each a In Items(part.DesignAxes)
                Dim n = CStr(a.Name).ToUpperInvariant().Replace("-", "").Replace(" ", "")
                If n.StartsWith(key & "AXIS") OrElse n = key Then Return a
            Next
            Throw New InvalidOperationException("The " & key & " axis was not found among: " & String.Join(", ", Items(part.DesignAxes).ConvertAll(Function(x) CStr(x.Name))))
        End Function

        ''' <summary>The members of an Alibre collection. Some (DesignPlanes ...) cannot be walked with For Each,
        ''' so they are read with Count and Item - 0- or 1-based, whichever the collection uses.</summary>
        Private Shared Function Items(coll As Object) As List(Of Object)
            Dim list As New List(Of Object)
            Dim n = CInt(coll.Count)
            Dim first = 0
            Try
                If coll.Item(0) Is Nothing Then first = 1
            Catch
                first = 1
            End Try
            For i = first To n - 1 + first
                Try
                    list.Add(coll.Item(i))
                Catch
                End Try
            Next
            Return list
        End Function

        ''' <summary>A closed outline in sketch coordinates (mm). A point {x, y, cx, cy} is reached by an arc about (cx, cy).</summary>
        Private Shared Sub Polygon(sk As Object, pts As List(Of Double()), Optional swapArcs As Boolean = False)
            sk.BeginChange()
            Try
                For i = 0 To pts.Count - 1
                    Dim a = pts(i), b = pts((i + 1) Mod pts.Count)
                    If b.Length = 4 Then
                        If swapArcs Then
                            sk.Figures.AddCircularArcByCenterStartEnd(b(2) * U, b(3) * U, b(0) * U, b(1) * U, a(0) * U, a(1) * U)
                        Else
                            sk.Figures.AddCircularArcByCenterStartEnd(b(2) * U, b(3) * U, a(0) * U, a(1) * U, b(0) * U, b(1) * U)
                        End If
                    Else
                        sk.Figures.AddLine(a(0) * U, a(1) * U, b(0) * U, b(1) * U)
                    End If
                Next
            Finally
                sk.EndChange()
            End Try
        End Sub

        ''' <summary>Pappus: volume (cm³) of the outline (r, y in mm) turned about the Y axis; arcs as 48 short lines.</summary>
        Private Shared Function RevolvedVolume(pts As List(Of Double())) As Double
            Dim flat As New List(Of Double())
            For i = 0 To pts.Count - 1
                Dim b = pts(i)
                If b.Length = 4 AndAlso flat.Count > 0 Then
                    Dim a = flat(flat.Count - 1)
                    Dim a0 = Math.Atan2(a(1) - b(3), a(0) - b(2)), a1 = Math.Atan2(b(1) - b(3), b(0) - b(2))
                    Dim rr = Math.Sqrt((a(0) - b(2)) ^ 2 + (a(1) - b(3)) ^ 2)
                    For j = 1 To 48
                        Dim t = a0 + (a1 - a0) * j / 48
                        flat.Add(New Double() {b(2) + rr * Math.Cos(t), b(3) + rr * Math.Sin(t)})
                    Next
                Else
                    flat.Add(New Double() {b(0), b(1)})
                End If
            Next
            Dim v = 0.0
            For i = 0 To flat.Count - 1
                Dim a = flat(i), b = flat((i + 1) Mod flat.Count)
                v += (a(0) * a(0) + a(0) * b(0) + b(0) * b(0)) * (b(1) - a(1))
            Next
            Return Math.Abs(v) * Math.PI / 3 * U * U * U
        End Function

        Private Shared Function Volume(part As Object) As Double
            Return CDbl(part.PhysicalProperties(AD_HIGH).Volume)
        End Function

        Private Shared Function CgY(part As Object) As Double
            Dim x = 0.0, y = 0.0, zz = 0.0
            part.PhysicalProperties(AD_HIGH).GetCenterOfGravity(x, y, zz)
            Return y
        End Function
    End Class

End Namespace
