Imports System.IO
Imports System.IO.Compression
Imports System.Drawing
Imports System.Runtime.InteropServices

Public Class WinampSkin
    ' Variabel untuk menyimpan lokasi file skin saat ini
    Private _pathSkin As String

    Public Structure SkinColors
        Public Normal As Color      ' Teks Lagu Biasa
        Public Current As Color     ' Teks Lagu Aktif
        Public NormalBG As Color    ' Background Playlist
        Public SelectedBG As Color  ' Background Lagu Terpilih
        Public FontName As String   ' Nama Font
        Public Mbg As Color         ' (Opsional) Minibrowser BG
        Public Mfg As Color         ' (Opsional) Minibrowser FG
    End Structure

    Public Sub New(pathFile As String)
        _pathSkin = pathFile
    End Sub

    Public Function GetPlaylistColors() As SkinColors
        Dim c As New SkinColors()

        ' Default Colors (Fallback jika semua gagal)
        c.Normal = Color.FromArgb(0, 255, 0)
        c.Current = Color.White
        c.NormalBG = Color.Black
        c.SelectedBG = Color.FromArgb(0, 0, 198)
        c.FontName = "Arial"

        Dim rawText As String = AmbilTeks("PLEDIT.TXT")

        ' Jika kosong (baik dari ZIP maupun Resource tidak ketemu), return default
        If String.IsNullOrEmpty(rawText) Then Return c

        Try
            Dim lines() As String = rawText.Split(New String() {vbCrLf, vbCr, vbLf}, StringSplitOptions.RemoveEmptyEntries)

            For Each line As String In lines
                Dim txt As String = line.Trim()
                If txt.Length = 0 OrElse txt.StartsWith("[") Then Continue For

                Dim parts() As String = txt.Split("="c)
                If parts.Length = 2 Then
                    Dim key As String = parts(0).Trim().ToLower()
                    Dim val As String = parts(1).Trim()

                    Select Case key
                        Case "normal" : c.Normal = ParseWarna(val, c.Normal)
                        Case "current" : c.Current = ParseWarna(val, c.Current)
                        Case "normalbg" : c.NormalBG = ParseWarna(val, c.NormalBG)
                        Case "selectedbg" : c.SelectedBG = ParseWarna(val, c.SelectedBG)
                        Case "font" : c.FontName = val
                        Case "mbg" : c.Mbg = ParseWarna(val, Color.Black)
                        Case "mfg" : c.Mfg = ParseWarna(val, Color.White)
                    End Select
                End If
            Next
        Catch ex As Exception
        End Try

        Return c
    End Function

    ' --- HELPER: KONVERSI HEX STRING KE COLOR ---
    Private Function ParseWarna(hexString As String, defaultColor As Color) As Color
        Try
            If Not hexString.StartsWith("#") Then hexString = "#" & hexString
            Return ColorTranslator.FromHtml(hexString)
        Catch
            Return defaultColor
        End Try
    End Function

    Public Function GetPleditSettings() As PleditInfo
        Dim info As New PleditInfo()
        Dim rawText As String = AmbilTeks("PLEDIT.TXT")

        If String.IsNullOrEmpty(rawText) Then Return info

        Dim lines() As String = rawText.Split(New String() {vbCrLf, vbCr, vbLf}, StringSplitOptions.RemoveEmptyEntries)

        For Each line As String In lines
            Dim textLine As String = line.Trim()
            If textLine.StartsWith("[") OrElse String.IsNullOrEmpty(textLine) Then Continue For

            Dim parts() As String = textLine.Split("="c)
            If parts.Length = 2 Then
                Dim key As String = parts(0).Trim().ToLower()
                Dim value As String = parts(1).Trim()
                Try
                    Select Case key
                        Case "normal" : info.NormalColor = ColorTranslator.FromHtml(value)
                        Case "current" : info.CurrentColor = ColorTranslator.FromHtml(value)
                        Case "normalbg" : info.NormalBGColor = ColorTranslator.FromHtml(value)
                        Case "selectedbg" : info.SelectedBGColor = ColorTranslator.FromHtml(value)
                        Case "font" : info.FontName = value
                    End Select
                Catch
                End Try
            End If
        Next
        Return info
    End Function

    ' ==================================================================================
    ' FUNGSI AMBIL WARNA VISUALIZER (VISCOLOR.TXT)
    ' ==================================================================================
    Public Function GetViscolors() As Color()
        ' Array untuk menyimpan 24 warna standar
        Dim visColors(23) As Color

        ' Gunakan fungsi AmbilTeks bawaan class ini untuk mengekstrak dari ZIP/Resource
        Dim rawText As String = AmbilTeks("VISCOLOR.TXT")

        ' Jika kosong (file tidak ditemukan), kembalikan array kosong
        If String.IsNullOrEmpty(rawText) Then Return visColors

        Try
            ' Memisahkan teks menjadi baris-baris
            Dim lines() As String = rawText.Split(New String() {vbCrLf, vbCr, vbLf}, StringSplitOptions.RemoveEmptyEntries)
            Dim colorIndex As Integer = 0

            For Each line As String In lines
                Dim txt As String = line.Trim()

                ' Abaikan baris kosong atau komentar (diawali dengan //)
                If String.IsNullOrWhiteSpace(txt) OrElse txt.StartsWith("//") Then Continue For

                ' Pisahkan string berdasarkan koma untuk mendapat nilai R, G, B
                Dim rgbParts() As String = txt.Split(","c)

                If rgbParts.Length >= 3 AndAlso colorIndex < 24 Then
                    Dim r, g, b As Integer

                    ' Parse ke Integer dengan aman
                    If Integer.TryParse(rgbParts(0).Trim(), r) AndAlso
                       Integer.TryParse(rgbParts(1).Trim(), g) AndAlso
                       Integer.TryParse(rgbParts(2).Trim(), b) Then

                        ' Simpan ke array Color
                        visColors(colorIndex) = Color.FromArgb(r, g, b)
                        colorIndex += 1
                    End If
                End If

                ' Jika 24 warna sudah didapat, hentikan perulangan
                If colorIndex >= 24 Then Exit For
            Next
        Catch ex As Exception
            ' Jika terjadi error parsing, abaikan agar aplikasi tidak crash
        End Try

        Return visColors
    End Function

    ' ==================================================================================
    ' FUNGSI AMBIL GAMBAR (MODIFIED)
    ' ==================================================================================
    Public Function AmbilGambar(namaFileGambar As String) As Image
        Dim imgResult As Image = Nothing

        ' 1. COBA AMBIL DARI PATH EKSTERNAL (ZIP)
        If File.Exists(_pathSkin) Then
            Form2.wPC.Utama = False
            Form3.wEC.Utama = False

            Try
                Using fs As FileStream = New FileStream(_pathSkin, FileMode.Open, FileAccess.Read)
                    Using archive As New ZipArchive(fs, ZipArchiveMode.Read)
                        Dim entry As ZipArchiveEntry = archive.Entries.FirstOrDefault(Function(x) x.FullName.Equals(namaFileGambar, StringComparison.OrdinalIgnoreCase))
                        If entry IsNot Nothing Then
                            Using zipStream As Stream = entry.Open()
                                Dim ms As New MemoryStream()
                                zipStream.CopyTo(ms)
                                ms.Position = 0
                                imgResult = Image.FromStream(ms)
                            End Using
                        End If
                    End Using
                End Using
            Catch ex As Exception
                Form2.wPC.Utama = True
                Form3.wEC.Utama = True
                imgResult = Nothing
            End Try
        End If

        ' Jika sudah ketemu di ZIP, kembalikan hasilnya
        If imgResult IsNot Nothing Then Return imgResult

        ' 2. FALLBACK: AMBIL DARI RESOURCES
        ' Ambil nama file tanpa ekstensi (misal "MAIN.BMP" jadi "MAIN")
        Dim resName As String = Path.GetFileNameWithoutExtension(namaFileGambar)
        Try
            ' Menggunakan ResourceManager untuk mengambil object berdasarkan nama string
            Dim obj As Object = My.Resources.ResourceManager.GetObject(resName)
            If obj IsNot Nothing AndAlso TypeOf obj Is Image Then
                Return CType(obj, Image)
            End If
        Catch ex As Exception
            ' Resource tidak ditemukan
        End Try

        Return Nothing
    End Function

    <DllImport("user32.dll", EntryPoint:="LoadCursorFromFileW", CharSet:=CharSet.Unicode)>
    Private Shared Function LoadCursorFromFile(ByVal lpFileName As String) As IntPtr
    End Function

    ' ==================================================================================
    ' FUNGSI AMBIL CURSOR (VERSI FINAL: WIN32 API)
    ' ==================================================================================
    Public Function AmbilCursor(namaFileCur As String) As Cursor
        Dim cursorBytes() As Byte = Nothing

        ' -----------------------------------------------------------
        ' LANGKAH 1: DAPATKAN DATA MENTAH (BYTE ARRAY)
        ' -----------------------------------------------------------

        ' A. Cek dari ZIP (Skin External)
        If File.Exists(_pathSkin) Then
            Try
                Using fs As FileStream = New FileStream(_pathSkin, FileMode.Open, FileAccess.Read)
                    Using archive As New ZipArchive(fs, ZipArchiveMode.Read)
                        Dim entry As ZipArchiveEntry = archive.Entries.FirstOrDefault(Function(x) x.FullName.Equals(namaFileCur, StringComparison.OrdinalIgnoreCase))
                        If entry IsNot Nothing Then
                            Using zipStream As Stream = entry.Open()
                                Using ms As New MemoryStream()
                                    zipStream.CopyTo(ms)
                                    cursorBytes = ms.ToArray()
                                End Using
                            End Using
                        End If
                    End Using
                End Using
            Catch
            End Try
        End If

        ' B. Cek dari Resource (Internal) jika di ZIP tidak ada
        If cursorBytes Is Nothing Then
            Dim resName As String = Path.GetFileNameWithoutExtension(namaFileCur)
            Try
                Dim obj As Object = My.Resources.Resource1.ResourceManager.GetObject(resName)
                ' Pastikan resource adalah byte array (File)
                If obj IsNot Nothing AndAlso TypeOf obj Is Byte() Then
                    cursorBytes = CType(obj, Byte())
                End If
            Catch
            End Try
        End If

        ' Jika tidak ditemukan sama sekali
        If cursorBytes Is Nothing Then Return Nothing

        ' -----------------------------------------------------------
        ' LANGKAH 2: GUNAKAN WIN32 API UNTUK LOAD CURSOR
        ' -----------------------------------------------------------
        Dim tempFile As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() & ".cur")
        Dim resultCursor As Cursor = Nothing

        Try
            ' 1. Tulis byte ke file sementara
            File.WriteAllBytes(tempFile, cursorBytes)

            ' 2. Minta Windows (bukan .NET) untuk load kursornya
            '    Ini akan membaca transparansi dengan benar.
            Dim hCursor As IntPtr = LoadCursorFromFile(tempFile)

            ' 3. Jika berhasil (pointer tidak kosong), buat object Cursor .NET dari pointer itu
            If hCursor <> IntPtr.Zero Then
                resultCursor = New Cursor(hCursor)
            End If

        Catch ex As Exception
            ' Jika error, kembalikan nothing
            resultCursor = Nothing
        Finally
            ' 4. Bersihkan file sementara (kursor sudah di-load ke RAM oleh Windows)
            Try
                If File.Exists(tempFile) Then File.Delete(tempFile)
            Catch
            End Try
        End Try

        Return resultCursor
    End Function

    ' ==================================================================================
    ' FUNGSI AMBIL TEKS (MODIFIED)
    ' ==================================================================================
    Public Function AmbilTeks(namaFileTeks As String) As String
        Dim strResult As String = String.Empty

        ' 1. COBA DARI ZIP
        If File.Exists(_pathSkin) Then
            Try
                Using fs As FileStream = New FileStream(_pathSkin, FileMode.Open, FileAccess.Read)
                    Using archive As New ZipArchive(fs, ZipArchiveMode.Read)
                        Dim entry As ZipArchiveEntry = archive.Entries.FirstOrDefault(Function(x) x.FullName.Equals(namaFileTeks, StringComparison.OrdinalIgnoreCase))
                        If entry IsNot Nothing Then
                            Using zipStream As Stream = entry.Open()
                                Using reader As New StreamReader(zipStream)
                                    strResult = reader.ReadToEnd()
                                End Using
                            End Using
                        End If
                    End Using
                End Using
            Catch
                strResult = String.Empty
            End Try
        End If

        If Not String.IsNullOrEmpty(strResult) Then Return strResult

        ' 2. FALLBACK RESOURCES
        Dim resName As String = Path.GetFileNameWithoutExtension(namaFileTeks)
        Try
            Dim obj As Object = My.Resources.Resource1.ResourceManager.GetObject(resName)
            ' Biasanya teks di resource dikembalikan sebagai String
            If obj IsNot Nothing AndAlso TypeOf obj Is String Then
                Return CType(obj, String)
            End If
        Catch
        End Try

        Return String.Empty
    End Function

    ' ==================================================================================
    ' FUNGSI AMBIL ICON (MODIFIED)
    ' ==================================================================================
    Public Function AmbilIcon(namaFileIcon As String) As Icon
        Dim icoResult As Icon = Nothing

        ' 1. COBA DARI ZIP
        If File.Exists(_pathSkin) Then
            Try
                Using fs As FileStream = New FileStream(_pathSkin, FileMode.Open, FileAccess.Read)
                    Using archive As New ZipArchive(fs, ZipArchiveMode.Read)
                        Dim entry As ZipArchiveEntry = archive.Entries.FirstOrDefault(Function(x) x.FullName.Equals(namaFileIcon, StringComparison.OrdinalIgnoreCase))
                        If entry IsNot Nothing Then
                            Using zipStream As Stream = entry.Open()
                                Using ms As New MemoryStream()
                                    zipStream.CopyTo(ms)
                                    ms.Position = 0
                                    icoResult = New Icon(ms)
                                End Using
                            End Using
                        End If
                    End Using
                End Using
            Catch
                icoResult = Nothing
            End Try
        End If

        If icoResult IsNot Nothing Then Return icoResult

        ' 2. FALLBACK RESOURCES
        Dim resName As String = Path.GetFileNameWithoutExtension(namaFileIcon)
        Try
            Dim obj As Object = My.Resources.ResourceManager.GetObject(resName)

            ' Jika tersimpan sebagai Icon
            If obj IsNot Nothing AndAlso TypeOf obj Is Icon Then
                Return CType(obj, Icon)
                ' Jika tersimpan sebagai Byte Array (file .ico raw)
            ElseIf obj IsNot Nothing AndAlso TypeOf obj Is Byte() Then
                Using ms As New MemoryStream(CType(obj, Byte()))
                    Return New Icon(ms)
                End Using
            End If
        Catch
        End Try

        Return Nothing
    End Function

    Public Function PotongGambar(gambarSumber As Image, x As Integer, y As Integer, w As Integer, h As Integer) As Bitmap
        If gambarSumber Is Nothing Then Return Nothing
        If w <= 0 Or h <= 0 Then Return Nothing

        Try
            Dim potongan As New Bitmap(w, h)
            Using g As Graphics = Graphics.FromImage(potongan)
                g.DrawImage(gambarSumber, New Rectangle(0, 0, w, h), New Rectangle(x, y, w, h), GraphicsUnit.Pixel)
            End Using
            Return potongan
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

End Class

Public Class PleditInfo
    Public Property NormalColor As Color = Color.FromArgb(0, 255, 0)
    Public Property CurrentColor As Color = Color.White
    Public Property NormalBGColor As Color = Color.Black
    Public Property SelectedBGColor As Color = Color.Blue
    Public Property FontName As String = "Arial"
End Class