' KOCH Tools - Alibre Design add-on (loader)
' (c) 2026 KOCH Engineering (Henrik J. Koch, Denmark) - MIT License
'
' This small DLL is what Alibre loads and locks. It reads KochTools.Core.dll into memory
' (so that file is never locked). After installing a new core, the core notices it
' and reloads itself without restarting Alibre Design.

Option Strict Off

Imports System.IO
Imports System.Reflection
Imports System.Windows.Forms
Imports AlibreAddOn
Imports AlibreX

Namespace AlibreAddOnAssembly

    Public Module AlibreAddOn
        Private _root As IADRoot
        Private _addOn As KochToolsAddOn

        Public Sub AddOnLoad(ByVal hwnd As IntPtr, ByVal pAutomationHook As IAutomationHook, ByVal unused As IntPtr)
            _root = CType(pAutomationHook.Root, IADRoot)
            _addOn = New KochToolsAddOn(_root, hwnd)
        End Sub

        Public Sub AddOnUnload(ByVal hwnd As IntPtr, ByVal forceUnload As Boolean, ByRef cancel As Boolean, ByVal reserved1 As Integer, ByVal reserved2 As Integer)
            If _addOn IsNot Nothing Then _addOn.Shutdown()
            _addOn = Nothing
            _root = Nothing
        End Sub

        Public Function GetRoot() As IADRoot
            Return _root
        End Function

        Public Sub AddOnInvoke(ByVal hwnd As IntPtr, ByVal pAutomationHook As IntPtr, ByVal sessionName As String, ByVal isLicensed As Boolean, ByVal reserved1 As Integer, ByVal reserved2 As Integer)
        End Sub

        Public Function GetAddOnInterface() As IAlibreAddOn
            Return CType(_addOn, IAlibreAddOn)
        End Function
    End Module

    Public Class KochToolsAddOn
        Implements IAlibreAddOn

        Private Const ROOT_ID As Integer = 6300
        Private Const CMD_SCREW As Integer = 6301
        Private Const CMD_PALETTE As Integer = 6302
        Private Const CMD_ABOUT As Integer = 6309
        Private Const TITLE As String = "KOCH Tools"

        Private ReadOnly _root As IADRoot
        Private ReadOnly _hwnd As IntPtr
        Private ReadOnly _folder As String
        Private _core As Object
        Private _coreVersion As String = "?"

        Public Sub New(root As IADRoot, hwnd As IntPtr)
            _root = root
            _hwnd = hwnd
            _folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
            LoadCore()
        End Sub

        ' ---------------------------------------------------------------- core loading

        Private Sub LoadCore()
            Try
                Dim file = Path.Combine(_folder, "KochTools.Core.dll")
                Dim asm = Assembly.Load(IO.File.ReadAllBytes(file))
                _coreVersion = asm.GetName().Version.ToString(3)
                Dim t = asm.GetType("KochTools.Plugin", True)
                Dim logIt As Action(Of String) = AddressOf Log.Write
                ' the core can ask for a reload itself, after it has installed an update while Alibre runs
                Dim reloadIt As Action = AddressOf ReloadCore
                _core = Activator.CreateInstance(t, New Object() {_folder, logIt, reloadIt})
            Catch ex As Exception
                _core = Nothing
                Log.Write("Loading the core failed: " & ex.ToString())
            End Try
        End Sub

        Private Sub UnloadCore()
            Try
                If _core IsNot Nothing Then CType(_core, IDisposable).Dispose()
            Catch ex As Exception
                Log.Write("Disposing the core failed: " & ex.Message)
            End Try
            _core = Nothing
        End Sub

        Private Sub ReloadCore()
            Dim before = _coreVersion
            UnloadCore()
            LoadCore()
            Log.Write("Reloaded core " & before & " -> " & _coreVersion & " (update)")
        End Sub

        Public Sub Shutdown()
            UnloadCore()
        End Sub

        ' ---------------------------------------------------------------- session

        ''' <summary>The Alibre session the command was clicked in (falls back to the top-most window).</summary>
        Private Function ResolveSession(sessionIdentifier As String) As Object
            Try
                If Not String.IsNullOrEmpty(sessionIdentifier) Then
                    For Each s In _root.Sessions
                        If String.Equals(s.Identifier, sessionIdentifier, StringComparison.OrdinalIgnoreCase) Then Return s
                    Next
                End If
            Catch
            End Try
            Try
                Return _root.TopmostSession
            Catch
                Return Nothing
            End Try
        End Function

        ' ---------------------------------------------------------------- IAlibreAddOn

        Public ReadOnly Property RootMenuItem As Integer Implements IAlibreAddOn.RootMenuItem
            Get
                Return ROOT_ID
            End Get
        End Property

        Public Function HasSubMenus(menuId As Integer) As Boolean Implements IAlibreAddOn.HasSubMenus
            Return menuId = ROOT_ID
        End Function

        Public Function SubMenuItems(menuId As Integer) As Array Implements IAlibreAddOn.SubMenuItems
            If menuId <> ROOT_ID Then Return Nothing
            Return New Integer() {CMD_SCREW, CMD_PALETTE, CMD_ABOUT}
        End Function

        Public Function MenuItemText(menuId As Integer) As String Implements IAlibreAddOn.MenuItemText
            Select Case menuId
                Case ROOT_ID : Return "KOCH Tools"
                Case CMD_SCREW : Return "Screws and nuts…"
                Case CMD_PALETTE : Return "Colour palette…"
                Case CMD_ABOUT : Return "About…"
                Case Else : Return String.Empty
            End Select
        End Function

        Public Function MenuItemToolTip(menuId As Integer) As String Implements IAlibreAddOn.MenuItemToolTip
            Select Case menuId
                Case CMD_SCREW : Return "Screws (ISO 4762, 10642, 7380) and nuts (ISO 4032, 4035, DIN 562) with modelled thread"
                Case CMD_PALETTE : Return "A short colour test that suggests one of Alibre's colour palettes"
                Case CMD_ABOUT : Return "KOCH Engineering · Henrik J. Koch · Denmark"
                Case Else : Return "KOCH Engineering"
            End Select
        End Function

        Public Function MenuItemState(menuId As Integer, sessionIdentifier As String) As ADDONMenuStates Implements IAlibreAddOn.MenuItemState
            Return ADDONMenuStates.ADDON_MENU_ENABLED
        End Function

        Public Function MenuIcon(menuID As Integer) As String Implements IAlibreAddOn.MenuIcon
            If menuID = ROOT_ID Then Return String.Empty
            Return "KochTools.ico"
        End Function

        Public Function PopupMenu(menuId As Integer) As Boolean Implements IAlibreAddOn.PopupMenu
            Return False
        End Function

        Public Function InvokeCommand(menuId As Integer, sessionIdentifier As String) As IAlibreAddOnCommand Implements IAlibreAddOn.InvokeCommand
            Dim owner As IWin32Window = New AlibreWindow(_hwnd)
            Try
                If _core Is Nothing Then LoadCore()
                If _core Is Nothing Then
                    MessageBox.Show(owner, "The add-on could not start. See the log:" & vbCrLf & Log.FilePath, TITLE)
                    Return Nothing
                End If
                Select Case menuId
                    Case CMD_SCREW : _core.Screw(owner, ResolveSession(sessionIdentifier), _root)
                    Case CMD_PALETTE : _core.Palette(owner)
                    Case CMD_ABOUT : _core.ShowAbout(owner)
                End Select
            Catch ex As Exception
                Log.Write("Command " & menuId & " failed: " & ex.ToString())
                MessageBox.Show(owner, "Something went wrong: " & ex.Message & vbCrLf & vbCrLf & "Log: " & Log.FilePath, TITLE)
            End Try
            Return Nothing
        End Function

        Public Function HasPersistentDataToSave(sessionIdentifier As String) As Boolean Implements IAlibreAddOn.HasPersistentDataToSave
            Return False
        End Function

        Public Sub SaveData(pCustomData As IStream, sessionIdentifier As String) Implements IAlibreAddOn.SaveData
        End Sub

        Public Sub LoadData(pCustomData As IStream, sessionIdentifier As String) Implements IAlibreAddOn.LoadData
        End Sub

        Public Function UseDedicatedRibbonTab() As Boolean Implements IAlibreAddOn.UseDedicatedRibbonTab
            Return False
        End Function

        Private Sub IAlibreAddOn_setIsAddOnLicensed(isLicensed As Boolean) Implements IAlibreAddOn.setIsAddOnLicensed
        End Sub
    End Class

    Friend Class AlibreWindow
        Implements IWin32Window
        Private ReadOnly _h As IntPtr
        Public Sub New(h As IntPtr)
            _h = h
        End Sub
        Public ReadOnly Property Handle As IntPtr Implements IWin32Window.Handle
            Get
                Return _h
            End Get
        End Property
    End Class

    Public Module Log
        Public ReadOnly FilePath As String = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Alibre AddOns", "KochTools", "addon.log")
        Public Sub Write(msg As String)
            Try
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath))
                File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") & "  " & msg & Environment.NewLine)
            Catch
            End Try
        End Sub
    End Module

End Namespace
