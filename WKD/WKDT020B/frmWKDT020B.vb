Imports Microsoft.VisualBasic.FileIO
Imports Com.Wao.KDS.CustomFunction
Imports System.Text
Imports System.Windows.Forms

Public Class frmWKDT020B

    Private Sub frmWKDT020B_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        ' システム日付
        Dim sysDate As Date = Now
        lblSysDate.Text = sysDate.ToString("yyyy/MM/dd")
        lblSysDate.AutoSize = True

        rdoShoriKubun_0.Checked = True

    End Sub

    Private Sub btnOutput_Click(sender As Object, e As EventArgs) Handles btnOutput.Click

        Dim dba As New WKDT020BDBAccess
        Dim targetFilePath As String = String.Empty
        Dim targetList As New List(Of TNenchoEntity)

        Using frmFileDialog As New OpenFileDialog
            frmFileDialog.FileName = "出力対象指定.csv"
            frmFileDialog.Filter = "CSV ファイル(*.csv)|*.csv"
            frmFileDialog.Title = "ファイルを選択してください"
            ' ダイアログを表示する
            If frmFileDialog.ShowDialog() = DialogResult.OK Then
                targetFilePath = frmFileDialog.FileName
            Else
                Return
            End If
        End Using

        ' TextFieldParserを使ってCSVファイルを読み込む（Shift-JIS指定）
        'Using parser As New TextFieldParser(targetFilePath, Encoding.GetEncoding("Shift_JIS"))
        '    parser.TextFieldType = FieldType.Delimited
        '    parser.SetDelimiters(",") '区切り文字はカンマ
        '    While Not parser.EndOfData
        '        Dim fields As String() = parser.ReadFields
        '        Dim target As New TNenchoEntity
        '        target.ownerno = fields(0) ' 顧客番号（オーナーＮｏ）
        '        target.instno = fields(1) ' 顧客番号（インストラクターＮｏ）
        '        target.tainen = fields(2).Substring(0, 4) ' 退職年
        '        target.taituki = fields(2).Substring(4, 2) ' 退職月
        '        target.taihi = fields(2).Substring(6, 2) ' 退職日

        '        targetList.Add(target)
        '    End While
        'End Using

        ' TextFieldParserを使ってCSVファイルを読み込む（Shift-JIS指定）
        Using parser As New TextFieldParser(targetFilePath, Encoding.GetEncoding("Shift_JIS"))
            parser.TextFieldType = FieldType.Delimited
            parser.SetDelimiters(",") '区切り文字はカンマ
            parser.HasFieldsEnclosedInQuotes = True
            parser.TrimWhiteSpace = True

            Dim lineNo As Integer = 0

            While Not parser.EndOfData
                lineNo += 1

                Dim fields As String() = Nothing
                Try
                    fields = parser.ReadFields()
                Catch ex As MalformedLineException
                    MessageBox.Show(
                $"出力対象指定CSVの形式が不正です。{vbCrLf}" &
                $"行番号：{lineNo}{vbCrLf}" &
                $"内容：{ex.Message}{vbCrLf}" &
                $"ファイル：{targetFilePath}",
                "",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            )
                    Return
                End Try

                ' 空行（例：改行だけ）をエラー
                If fields Is Nothing OrElse fields.Length = 0 Then
                    MessageBox.Show(
                $"出力対象指定CSVに空白行があります。{vbCrLf}" &
                $"行番号：{lineNo}{vbCrLf}" &
                $"ファイル：{targetFilePath}",
                "",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            )
                    Return
                End If

                ' 期待項目数チェック（ownerno, instno, yyyymmdd）
                If fields.Length <> 3 Then
                    MessageBox.Show(
                $"出力対象指定CSVの項目数が不正です。{vbCrLf}" &
                $"項目数：{fields.Length}{vbCrLf}" &
                $"内容：{String.Join(",", fields)}{vbCrLf}" &
                $"ファイル：{targetFilePath}",
                "",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            )
                    Return
                End If

                Dim ownerno As String = If(fields(0), "").Trim()
                Dim instno As String = If(fields(1), "").Trim()
                Dim taishokuYmd As String = If(fields(2), "").Trim()

                ' 空欄チェック（1つでも空ならエラー）
                If String.IsNullOrEmpty(ownerno) OrElse String.IsNullOrEmpty(instno) OrElse String.IsNullOrEmpty(taishokuYmd) Then
                    MessageBox.Show(
                $"出力対象指定CSVに空白項目があります。（オーナーNo/インストNo/退職年月日）{vbCrLf}" &
                $"内容：{String.Join(",", fields)}{vbCrLf}" &
                $"ファイル：{targetFilePath}",
                "",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            )
                    Return
                End If

                ' 退職年月日フォーマット（yyyyMMdd）チェック：ここで落とさない
                Dim tainenDate As Date
                If Not Date.TryParseExact(taishokuYmd, "yyyyMMdd", Nothing, Globalization.DateTimeStyles.None, tainenDate) Then
                    MessageBox.Show(
                $"退職年月日が正しくありません。（yyyyMMdd）{vbCrLf}" &
                $"退職年月日：{taishokuYmd}{vbCrLf}" &
                $"ファイル：{targetFilePath}",
                "",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            )
                    Return
                End If

                ' ここまで来たら安全に格納
                Dim target As New TNenchoEntity
                target.ownerno = ownerno
                target.instno = instno
                target.tainen = taishokuYmd.Substring(0, 4) ' 退職年
                target.taituki = taishokuYmd.Substring(4, 2) ' 退職月
                target.taihi = taishokuYmd.Substring(6, 2) ' 退職日

                targetList.Add(target)
            End While
        End Using

        ' 1件も無い（ヘッダだけ等）もエラーにするならここで止める
        If targetList.Count = 0 Then
            MessageBox.Show(
        $"出力対象指定CSVにデータ行がありません。{vbCrLf}ファイル：{targetFilePath}",
        "",
        MessageBoxButtons.OK,
        MessageBoxIcon.Information
    )
            Return
        End If

        ' 処理区分=再出力
        If rdoShoriKubun_1.Checked Then
            ' 処理年月のチェック（フォーマットおよび範囲）
            Dim nengetuDate As Date
            If Not Date.TryParseExact(txtShoriNengetsu.Text, "yyyy/MM", Nothing, Globalization.DateTimeStyles.None, nengetuDate) Then
                MessageBox.Show("処理年月が正しくありません。（" & txtShoriNengetsu.Text & "）", "", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
        End If

        Dim dtErrOwn As New DataTable()
        dtErrOwn.Columns.Add("オーナー№", GetType(String))

        For Each target As TNenchoEntity In targetList

            ' オーナーマスタ存在チェック
            Dim dtOwn As DataTable = dba.GetOwner(target.ownerno)
            If dtOwn.Rows.Count <= 0 Then
                ' エラー情報を追加
                Dim newRow As DataRow = dtErrOwn.NewRow()
                newRow("オーナー№") = target.ownerno
                dtErrOwn.Rows.Add(newRow)
                ' チェックは続行
                Continue For
            End If

            ' 退職年月日のチェック（フォーマットおよび範囲）
            Dim tainenDate As Date

            ' 日付形式の確認
            If Not Date.TryParseExact(target.tainen & target.taituki & target.taihi, "yyyyMMdd", Nothing, Globalization.DateTimeStyles.None, tainenDate) Then
                MessageBox.Show("退職年月日が正しくありません。（" & target.tainen & target.taituki & target.taihi & "）", "", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
        Next

        ' エラーがあればCSV出力して処理終了
        If dtErrOwn.Rows.Count > 0 Then
            ' オーナーNoの重複を排除して昇順でソート
            Dim sortedDistinctDt As DataTable = dtErrOwn.DefaultView.ToTable(True, "オーナー№")
            sortedDistinctDt.DefaultView.Sort = "オーナー№ ASC"
            sortedDistinctDt = sortedDistinctDt.DefaultView.ToTable()

            ' CSV出力
            Dim fileNameE As String = "退職源泉徴収票作表データ作成_オーナーマスタ存在チェックリスト.csv"
            Dim filePathE As String = WriteCsvData(sortedDistinctDt, SettingManager.GetInstance.OutputDirectory, fileNameE, True,, True)

            MessageBox.Show("オーナーマスタ存在チェックエラー" & vbCrLf &
            "「" & filePathE & "」を参照してください。", "", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End If

        Dim dt As DataTable = Nothing

        ' 年調作表データ取得
        dt = dba.GetTNencho(txtShoriNengetsu.Text.Replace("/", ""), targetList)
        'データが存在しない場合
        If dt.Rows.Count <= 0 Then
            ' 処理区分=再出力
            If rdoShoriKubun_1.Checked Then
                MessageBox.Show("該当データが存在しません。", "", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            'データが存在する場合
        Else
            ' 処理区分=新規
            If rdoShoriKubun_0.Checked Then
                If MessageBox.Show("データが既に存在します。処理を継続しますか？", "", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) = DialogResult.Cancel Then
                    Return
                End If
            End If
        End If

        ' 処理区分=新規
        If rdoShoriKubun_0.Checked Then
            ' 年調作表データ削除
            If Not dba.DeleteTNencho(txtShoriNengetsu.Text.Replace("/", ""), targetList) Then
                Return
            End If

            For Each target As TNenchoEntity In targetList
                ' インストラクターデータ更新
                If Not dba.UpdateTInstructorFurikomi(Me.ProductName, txtShoriNengetsu.Text.Replace("/", ""), target.ownerno, target.instno, target.tainen, target.taituki, target.taihi) Then
                    Return
                End If
            Next

            ' 年調作表データ作成
            If Not dba.InsertTNencho(txtShoriNengetsu.Text.Replace("/", ""), Me.ProductName, targetList) Then
                Return
            End If

            ' 年調作表データ取得
            dt = dba.GetTNencho(txtShoriNengetsu.Text.Replace("/", ""), targetList)
            'データが存在しない場合
            If dt.Rows.Count <= 0 Then
                MessageBox.Show("該当データが存在しません。", "", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

        Else

        End If

        Dim ci As New System.Globalization.CultureInfo("ja-JP", False)
        ci.DateTimeFormat.Calendar = New System.Globalization.JapaneseCalendar()
        Dim jpCalendar As New System.Globalization.JapaneseCalendar()

        dt.Columns("dtnengetu").ReadOnly = False
        dt.Columns("dtnen").ReadOnly = False
        dt.Columns("seiyyyy").ReadOnly = False
        dt.Columns("seiyyyymmdd").ReadOnly = False
        dt.Columns("nyutaishabi").ReadOnly = False

        '2026/11/11 ADD START
        dt.Columns.Add("nyutaigengou", GetType(String))
        dt.Columns.Add("mukou", GetType(String))
        '2026/11/11 ADD E N D


        For Each row As DataRow In dt.Rows
            If CnvStr(row("dtnengetu")).Length = 6 Then
                Dim days As Date = CnvDat(row("dtnengetu").ToString & "01")
                Dim gengou As String = days.ToString("gg", ci)
                Dim wareki As Integer = jpCalendar.GetYear(days)
                Dim dtnen As String = (wareki Mod 100).ToString("00")
                row("dtnengetu") = gengou
                row("dtnen") = dtnen
            End If

            If CnvStr(row("seiyyyymmdd")).Length = 8 Then
                Dim seiday As Date = CnvDat(row("seiyyyymmdd").ToString)
                Dim seigengou As String = seiday.ToString("gg", ci)
                Dim seiwareki As Integer = jpCalendar.GetYear(seiday)
                Dim seinen As String = (seiwareki Mod 100).ToString("00")
                row("seiyyyy") = seigengou
                row("seiyyyymmdd") = seinen & seiday.ToString("MMdd")
            End If

            If CnvStr(row("nyutaishabi")).Length = 8 Then
                Dim nyutaishabi As String = row("nyutaishabi").ToString()
                Dim nyutaishayear As Integer = Integer.Parse(nyutaishabi.Substring(0, 4))
                Dim nyutaiwareki As Integer = jpCalendar.GetYear(New DateTime(nyutaishayear, 1, 1))
                Dim nyutainen As String = (nyutaiwareki Mod 100).ToString("00")
                row("nyutaishabi") = nyutainen & nyutaishabi.Substring(4, 4)
            End If

            '2026/12/08 ADD START

            Dim shushoku As String = CnvStr(row("shushokuran"))

            If shushoku = "＊" Then
                ' 摘要欄を「中途就」に変更
                row("tekiyoran") = "中途就"

                ' 就職欄をブランクに変更
                row("shushokuran") = ""

            End If

            '2026/12/08 ADD E N D

        Next

        Dim msg As New StringBuilder()
        msg.AppendLine("以下のCSVファイルが出力されました。")

        ' 源泉徴収票に出力する行を抽出
        Dim query1 = From row In dt.AsEnumerable()
                     Where Not row.Field(Of String)("chohyoshurui") = "給与支払報告書"
                     Select row

        ' 結果を新しいDataTableに格納
        Dim dt1 As DataTable = dt.Clone() ' 構造をコピー
        For Each row In query1
            dt1.ImportRow(row) ' 行を新しいDataTableに追加
        Next

        ' 源泉徴収票に不要な列を削除
        dt1.Columns.Remove("postno") ' オーナー郵便番号
        dt1.Columns.Remove("koumei")

            If SettingManager.GetInstance.OutputType = SettingManager.EnmOutputType.Specify Then
            Dim folderDialog As New FolderBrowserDialog()
            If folderDialog.ShowDialog() = DialogResult.OK Then
                SettingManager.GetInstance.OutputDirectory = folderDialog.SelectedPath
            Else
                Return
            End If
        End If

        ' ＣＳＶファイル出力
        'Dim fileName As String = "源泉徴収票_" & txtShoriNengetsu.Text.Replace("/", "") & ".csv"
        Dim fileName As String = "退職分源泉徴収票.csv"
        Dim filePath As String = WriteCsvData(dt1, SettingManager.GetInstance.OutputDirectory, fileName,,, True)
        msg.AppendLine("・" & filePath)

        ' 送付状に出力する行を抽出
        Dim query3 = From row In dt.AsEnumerable()
                     Let Category = GetCategory(row.Field(Of String)("chohyoshurui"))
                     Group row By Ownerno = row.Field(Of String)("nys_ownerno"),
                                  Postno = row.Field(Of String)("postno"),
                                  Addr = row.Field(Of String)("addr"),
                                  Name = row.Field(Of String)("name"),
                                  Shurui = row.Field(Of String)("chohyoshurui"),
                                  Koumei = row.Field(Of String)("koumei"),
                                  Category = Category,
                                  Count = row.Field(Of Int64)("cnt") Into Grouped = Group
                     Order By Ownerno, Category
                     Select New With {
                    .Ownerno = Ownerno,
                    .Postno = Postno,
                    .Addr = Addr,
                    .Name = Name,
                    .Shurui = Shurui,
                    .koumei = Koumei,
                    .Count = Count
                    }

        ' 結果を新しいDataTableに格納
        Dim dt3 As New DataTable()
        dt3.Columns.Add("owner", GetType(String))
        dt3.Columns.Add("postno", GetType(String))
        dt3.Columns.Add("addr", GetType(String))
        dt3.Columns.Add("name", GetType(String))
        dt3.Columns.Add("shiryonm", GetType(String))
        dt3.Columns.Add("count", GetType(Int64))
        dt3.Columns.Add("school_owner", GetType(String))

        Dim shiryonm As String = String.Empty

        For Each row In query3
            If Not row.Shurui.Equals("給与支払報告書") Then
                shiryonm = String.Format("給与取得の源泉徴収票（{0}）", row.Shurui)
            Else
                shiryonm = row.Shurui
            End If

            ' koumei(オーナーNO) の結合
            Dim schoolOwner As String = ""
            Dim cleanKoumei As String = If(row.koumei, "").Trim()            ' 前後の空白を削除
            cleanKoumei = cleanKoumei.Replace(" ", "").Replace("　", "")     ' 半角/全角スペース削除

            If Not String.IsNullOrEmpty(cleanKoumei) Then
                schoolOwner = String.Format("{0}({1})", cleanKoumei, row.Ownerno)
            End If

            dt3.Rows.Add(row.Ownerno,
                 row.Postno,
                 row.Addr,
                 row.Name,
                 shiryonm,
                 row.Count,
                 schoolOwner)
        Next

        ' ＣＳＶファイル出力
        'Dim fileName3 As String = "送付状_" & txtShoriNengetsu.Text.Replace("/", "") & ".csv"
        Dim fileName3 As String = "退職分送付状.csv"
        Dim filePath3 As String = WriteCsvData(dt3, SettingManager.GetInstance.OutputDirectory, fileName3,,, True)
        msg.AppendLine("・" & filePath3)

        ' 各CSVファイルの行数をカウント
        Dim count1 As Integer = dt.Rows.Count
        Dim count3 As Integer = dt3.Rows.Count

        ' 件数を記録するDataTableを作成
        Dim dt4 As New DataTable()
        dt4.Columns.Add("ファイル名", GetType(String))
        dt4.Columns.Add("件数", GetType(Integer))

        ' 各ファイルの名前と件数をDataTableに追加
        dt4.Rows.Add("退職分源泉徴収票.csv", count1)
        dt4.Rows.Add("退職分送付状.csv", count3)

        ' 件数.csv を出力
        Dim fileName4 As String = "退職分件数.csv"
        Dim filePath4 As String = WriteCsvData(dt4, SettingManager.GetInstance.OutputDirectory, fileName4,,, True)
        msg.AppendLine("・" & filePath4)

        MessageBox.Show(msg.ToString(), "正常終了", MessageBoxButtons.OK, MessageBoxIcon.Information)

    End Sub

    Private Function GetCategory(shurui As String) As String
        Select Case shurui
            Case "受給者交付用"
                Return "1"
            Case "保存用"
                Return "2"
            Case "税務署提出用"
                Return "3"
            Case "給与支払報告書"
                Return "4"
            Case Else
                Return ""
        End Select
    End Function

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Me.Close()
    End Sub

    Private Sub rdoShoriKubun_0_CheckedChanged(sender As Object, e As EventArgs) Handles rdoShoriKubun_0.CheckedChanged
        ' システム日付
        Dim sysDate As Date = Now
        ' 処理年月
        txtShoriNengetsu.Text = sysDate.ToString("yyyy/MM")

        txtShoriNengetsu.Enabled = False
    End Sub

    Private Sub rdoShoriKubun_1_CheckedChanged(sender As Object, e As EventArgs) Handles rdoShoriKubun_1.CheckedChanged
        txtShoriNengetsu.Enabled = True
    End Sub
End Class