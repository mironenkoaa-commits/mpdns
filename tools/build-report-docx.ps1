$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = Split-Path -Parent $PSScriptRoot
$reportDir = Join-Path $root "docs\report"
$work = Join-Path $env:TEMP "opencode\refbuild"
if (-not (Test-Path $work)) { New-Item -ItemType Directory -Path $work | Out-Null }

$pandoc = Join-Path $env:LOCALAPPDATA "Pandoc\pandoc.exe"
$refPath = Join-Path $work "reference.docx"
$outPath = Join-Path $reportDir "Отчёт.docx"

function Write-ZipText([System.IO.Compression.ZipArchive]$zip, [string]$name, [string]$text) {
    $entry = $zip.GetEntry($name)
    if ($null -ne $entry) { $entry.Delete() }
    $new = $zip.CreateEntry($name)
    $stream = $new.Open()
    $bytes = (New-Object System.Text.UTF8Encoding($false)).GetBytes($text)
    $stream.Write($bytes, 0, $bytes.Length)
    $stream.Close()
}

function Read-ZipText([System.IO.Compression.ZipArchive]$zip, [string]$name) {
    $entry = $zip.GetEntry($name)
    $reader = New-Object System.IO.StreamReader($entry.Open(), [System.Text.Encoding]::UTF8)
    $text = $reader.ReadToEnd()
    $reader.Close()
    return $text
}

# ---------- 1. Базовый reference.docx ----------
if (Test-Path $refPath) { Remove-Item $refPath -Force }
$tmpRef = Join-Path $work "default.docx"
if (-not (Test-Path $tmpRef)) {
    cmd /c "`"$pandoc`" --print-default-data-file reference.docx > `"$tmpRef`""
}
Copy-Item $tmpRef $refPath -Force

$rpr = '<w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman" w:eastAsia="Times New Roman"/><w:sz w:val="28"/><w:szCs w:val="28"/></w:rPr>'
$rprBold = '<w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman" w:eastAsia="Times New Roman"/><w:b/><w:bCs/><w:color w:val="000000"/><w:sz w:val="28"/><w:szCs w:val="28"/></w:rPr>'
$rprH1 = '<w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman" w:eastAsia="Times New Roman"/><w:b/><w:bCs/><w:color w:val="000000"/><w:sz w:val="32"/><w:szCs w:val="32"/></w:rPr>'
$rprCaption = '<w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman" w:eastAsia="Times New Roman"/><w:sz w:val="24"/><w:szCs w:val="24"/></w:rPr>'
$rprCode = '<w:rPr><w:rFonts w:ascii="Consolas" w:hAnsi="Consolas" w:cs="Consolas"/><w:sz w:val="18"/><w:szCs w:val="18"/></w:rPr>'

$pBody = '<w:pPr><w:spacing w:before="0" w:after="0" w:line="360" w:lineRule="auto"/><w:ind w:firstLine="709"/><w:jc w:val="both"/></w:pPr>'
$pCompact = '<w:pPr><w:spacing w:before="0" w:after="0" w:line="240" w:lineRule="auto"/><w:ind w:firstLine="0" w:left="0"/><w:jc w:val="left"/></w:pPr>'
$pHeading1 = '<w:pPr><w:keepNext/><w:pageBreakBefore/><w:spacing w:before="0" w:after="240" w:line="360" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="center"/><w:outlineLvl w:val="0"/></w:pPr>'
$pHeading2 = '<w:pPr><w:keepNext/><w:spacing w:before="240" w:after="120" w:line="360" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="left"/><w:outlineLvl w:val="1"/></w:pPr>'
$pHeading3 = '<w:pPr><w:keepNext/><w:spacing w:before="120" w:after="60" w:line="360" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="left"/><w:outlineLvl w:val="2"/></w:pPr>'
$pCaption = '<w:pPr><w:spacing w:before="120" w:after="240" w:line="240" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="center"/></w:pPr>'
$pCenter = '<w:pPr><w:spacing w:before="0" w:after="0" w:line="360" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="center"/></w:pPr>'
$pCode = '<w:pPr><w:keepLines/><w:spacing w:before="0" w:after="0" w:line="240" w:lineRule="auto"/><w:ind w:firstLine="0" w:left="284"/><w:jc w:val="left"/></w:pPr>'

$zip = [System.IO.Compression.ZipFile]::Open($refPath, [System.IO.Compression.ZipArchiveMode]::Update)
$styles = Read-ZipText $zip "word/styles.xml"

function Set-ParaStyle([string]$styles, [string]$id, [string]$pPr, [string]$rPr) {
    $pattern = '(<w:style [^>]*w:styleId="' + [regex]::Escape($id) + '"[^>]*>)([\s\S]*?)(</w:style>)'
    $m = [regex]::Match($styles, $pattern)
    if (-not $m.Success) { return $styles }
    $inner = $m.Groups[2].Value
    $inner = [regex]::Replace($inner, '<w:pPr>[\s\S]*?</w:pPr>', '')
    $inner = [regex]::Replace($inner, '<w:rPr>[\s\S]*?</w:rPr>', '')
    $inner = $inner.TrimEnd()
    $replacement = $m.Groups[1].Value + $inner + $pPr + $rPr + $m.Groups[3].Value
    return $styles.Remove($m.Index, $m.Length).Insert($m.Index, $replacement)
}

$styles = Set-ParaStyle $styles "Normal" '<w:pPr><w:spacing w:before="0" w:after="0" w:line="360" w:lineRule="auto"/></w:pPr>' $rpr
$styles = Set-ParaStyle $styles "BodyText" $pBody $rpr
$styles = Set-ParaStyle $styles "FirstParagraph" $pBody $rpr
$styles = Set-ParaStyle $styles "Compact" '<w:pPr><w:spacing w:before="0" w:after="0" w:line="360" w:lineRule="auto"/><w:ind w:firstLine="0" w:left="425"/><w:jc w:val="left"/></w:pPr>' $rpr
$styles = Set-ParaStyle $styles "Heading1" $pHeading1 $rprH1
$styles = Set-ParaStyle $styles "Heading2" $pHeading2 $rprBold
$styles = Set-ParaStyle $styles "Heading3" '<w:pPr><w:keepNext/><w:spacing w:before="120" w:after="60" w:line="360" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="left"/><w:outlineLvl w:val="2"/></w:pPr>' '<w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman" w:eastAsia="Times New Roman"/><w:b/><w:bCs/><w:color w:val="000000"/><w:sz w:val="28"/><w:szCs w:val="28"/></w:rPr>'
$styles = Set-ParaStyle $styles "ImageCaption" $pCaption $rprCaption
$styles = Set-ParaStyle $styles "TableCaption" '<w:pPr><w:keepNext/><w:spacing w:before="120" w:after="120" w:line="240" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="left"/></w:pPr>' $rprCaption
$styles = Set-ParaStyle $styles "Caption" $pCaption $rprCaption
$styles = Set-ParaStyle $styles "TOCHeading" '<w:pPr><w:spacing w:before="0" w:after="360" w:line="360" w:lineRule="auto"/><w:ind w:firstLine="0"/><w:jc w:val="center"/></w:pPr>' $rprH1

# Границы таблиц
$styles = [regex]::Replace($styles, '<w:tblInd w:w="0" w:type="dxa"\s*/>', '<w:tblInd w:w="0" w:type="dxa"/><w:tblBorders><w:top w:val="single" w:sz="4" w:space="0" w:color="000000"/><w:left w:val="single" w:sz="4" w:space="0" w:color="000000"/><w:bottom w:val="single" w:sz="4" w:space="0" w:color="000000"/><w:right w:val="single" w:sz="4" w:space="0" w:color="000000"/><w:insideH w:val="single" w:sz="4" w:space="0" w:color="000000"/><w:insideV w:val="single" w:sz="4" w:space="0" w:color="000000"/></w:tblBorders>')

# Новые стили
$newStyles = @"
<w:style w:type="paragraph" w:customStyle="1" w:styleId="CenterLine"><w:name w:val="CenterLine"/><w:basedOn w:val="Normal"/><w:qFormat/>$pCenter$rpr</w:style>
<w:style w:type="paragraph" w:customStyle="1" w:styleId="CenterBold"><w:name w:val="CenterBold"/><w:basedOn w:val="Normal"/><w:qFormat/>$pCenter$rprBold</w:style>
<w:style w:type="paragraph" w:customStyle="1" w:styleId="TableText"><w:name w:val="Table Text"/><w:basedOn w:val="Normal"/><w:qFormat/><w:pPr><w:spacing w:before="0" w:after="0" w:line="240" w:lineRule="auto"/><w:ind w:firstLine="0" w:left="0"/><w:jc w:val="left"/></w:pPr><w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman" w:eastAsia="Times New Roman"/><w:sz w:val="22"/><w:szCs w:val="22"/></w:rPr></w:style><w:style w:type="paragraph" w:customStyle="1" w:styleId="SourceCode"><w:name w:val="Source Code"/><w:basedOn w:val="Normal"/><w:qFormat/>$pCode$rprCode</w:style>
"@
$styles = $styles.Replace('</w:styles>', $newStyles + '</w:styles>')

Write-ZipText $zip "word/styles.xml" $styles
$zip.Dispose()
"reference ready"

# ---------- 2. pandoc ----------
& $pandoc (Join-Path $reportDir "report.md") -f markdown+raw_attribute -t docx `
    --reference-doc $refPath --resource-path $reportDir -o (Join-Path $work "out.docx")
"pandoc done"

# ---------- 3. Постобработка ----------
$outDocx = Join-Path $work "out.docx"
$zip = [System.IO.Compression.ZipFile]::Open($outDocx, [System.IO.Compression.ZipArchiveMode]::Update)

$doc = Read-ZipText $zip "word/document.xml"

# 3.1 Оглавление вместо TOCPLACEHOLDER
$idx = $doc.IndexOf("TOCPLACEHOLDER")
if ($idx -ge 0) {
    $start = $doc.LastIndexOf("<w:p ", $idx)
    $start2 = $doc.LastIndexOf("<w:p>", $idx)
    if ($start2 -gt $start) { $start = $start2 }
    $end = $doc.IndexOf("</w:p>", $idx)
    $end = $end + 6
    $tocXml = '<w:p><w:pPr><w:pStyle w:val="TOCHeading"/></w:pPr><w:r><w:fldChar w:fldCharType="begin" w:dirty="true"/></w:r><w:r><w:instrText xml:space="preserve"> TOC \o "1-3" \h \z \u </w:instrText></w:r><w:r><w:fldChar w:fldCharType="separate"/></w:r></w:p>'

    # Кэшированное содержимое оглавления (видно в Google Docs до обновления поля)
    $md = Get-Content -Raw -Encoding UTF8 (Join-Path $reportDir "report.md")
    $cached = ""
    foreach ($line in ($md -split "`r?`n")) {
        if ($line -match '^(#{1,3})\s+(.+)$') {
            $level = $Matches[1].Length
            $text = $Matches[2].Trim()
            $indent = 0
            $bold = ""
            if ($level -eq 2) { $indent = 284 }
            if ($level -eq 3) { $indent = 568 }
            if ($level -eq 1) { $bold = '<w:b/>' }
            $escaped = [System.Security.SecurityElement]::Escape($text)
            $cached += '<w:p><w:pPr><w:spacing w:before="0" w:after="0" w:line="240" w:lineRule="auto"/><w:ind w:left="' + $indent + '" w:firstLine="0"/><w:jc w:val="left"/></w:pPr><w:r><w:rPr>' + $bold + '</w:rPr><w:t xml:space="preserve">' + $escaped + '</w:t></w:r></w:p>'
        }
    }
    $tocXml += $cached + '<w:p><w:r><w:fldChar w:fldCharType="end"/></w:r></w:p>'
    $doc = $doc.Remove($start, $end - $start).Insert($start, $tocXml)
    "toc inserted"
}

# 3.2 Параметры страницы и колонтитул
$sect = '<w:sectPr><w:footerReference w:type="default" r:id="rIdFooter9"/><w:titlePg/><w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:top="1134" w:right="850" w:bottom="1134" w:left="1701" w:header="709" w:footer="709" w:gutter="0"/><w:docGrid w:linePitch="360"/></w:sectPr>'
$doc = [regex]::Replace($doc, '<w:sectPr[\s\S]*?</w:sectPr>', [System.Text.RegularExpressions.MatchEvaluator]{ param($m) $sect })

# 3.4 Ширины колонок таблиц по объёму текста
$pageWidth = 9355
$widthEvaluator = [System.Text.RegularExpressions.MatchEvaluator]{
    param($m)
    $tbl = $m.Value
    $rows = [regex]::Matches($tbl, '<w:tr[\s\S]*?</w:tr>')
    $max = @()
    foreach ($row in $rows) {
        $cells = [regex]::Matches($row.Value, '<w:tc>[\s\S]*?</w:tc>')
        for ($c = 0; $c -lt $cells.Count; $c++) {
            $texts = [regex]::Matches($cells[$c].Value, '<w:t[^>]*>([^<]*)</w:t>')
            $len = 0
            foreach ($t in $texts) { $len += $t.Groups[1].Value.Length }
            if ($c -ge $max.Count) { $max += $len } elseif ($len -gt $max[$c]) { $max[$c] = $len }
        }
    }
    if ($max.Count -eq 0) { return $tbl }
    $weights = @()
    foreach ($len in $max) {
        $clamped = [Math]::Min([Math]::Max($len, 4), 80)
        $weights += [Math]::Sqrt($clamped)
    }
    $sum = ($weights | Measure-Object -Sum).Sum
    $widths = @()
    $total = 0
    for ($i = 0; $i -lt $weights.Count; $i++) {
        $wv = [int]([Math]::Round($pageWidth * $weights[$i] / $sum))
        if ($wv -lt 700) { $wv = 700 }
        $widths += $wv
        $total += $wv
    }
    $widths[$widths.Count - 1] = $widths[$widths.Count - 1] + ($pageWidth - $total)
    $grid = '<w:tblGrid>'
    foreach ($wv in $widths) { $grid += '<w:gridCol w:w="' + $wv + '" />' }
    $grid += '</w:tblGrid>'
    return [regex]::Replace($tbl, '<w:tblGrid>[\s\S]*?</w:tblGrid>', $grid)
}
$doc = [regex]::Replace($doc, '<w:tbl>[\s\S]*?</w:tbl>', $widthEvaluator)

# 3.4.1 Стиль текста внутри таблиц (12 пт) и полужирная шапка
$tableStyleEvaluator = [System.Text.RegularExpressions.MatchEvaluator]{
    param($m)
    $tbl = $m.Value
    $start = $tbl.IndexOf('<w:tr>')
    $end = $tbl.IndexOf('</w:tr>', [Math]::Max($start, 0))
    if ($start -ge 0 -and $end -gt $start) {
        $end = $end + 7
        $header = $tbl.Substring($start, $end - $start)
        $header = $header.Replace('<w:r><w:rPr>', '<w:r><w:rPr><w:b/><w:bCs/>')
        $header = $header.Replace('<w:r>', '<w:r><w:rPr><w:b/><w:bCs/></w:rPr>')
        $tbl = $tbl.Substring(0, $start) + $header + $tbl.Substring($end)
    }
    return $tbl.Replace('<w:pStyle w:val="Compact" />', '<w:pStyle w:val="TableText" />')
}
$doc = [regex]::Replace($doc, '<w:tbl>[\s\S]*?</w:tbl>', $tableStyleEvaluator)

# 3.5 Подписи «Таблица N — ...» не отрываются от таблицы
$captionEvaluator = [System.Text.RegularExpressions.MatchEvaluator]{
    param($m)
    $p = $m.Value
    $texts = [regex]::Matches($p, '<w:t[^>]*>([^<]*)</w:t>')
    $text = ""
    foreach ($t in $texts) { $text += $t.Groups[1].Value }
    if ($text -match '^Таблица\s+\d') {
        if ($p -match '<w:pPr>') {
            $rx = [regex]::new('(<w:pPr>\s*(?:<w:pStyle[^>]*/>)?)')
            return $rx.Replace($p, '$1<w:keepNext/>', 1)
        }
        return $p.Replace('<w:p>', '<w:p><w:pPr><w:keepNext/></w:pPr>')
    }
    return $p
}
$doc = [regex]::Replace($doc, '<w:p>[\s\S]*?</w:p>', $captionEvaluator)

Write-ZipText $zip "word/document.xml" $doc

# 3.3 Колонтитул
$footer = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:ftr xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:p><w:pPr><w:jc w:val="center"/></w:pPr><w:r><w:fldChar w:fldCharType="begin"/></w:r><w:r><w:instrText xml:space="preserve"> PAGE </w:instrText></w:r><w:r><w:fldChar w:fldCharType="separate"/></w:r><w:r><w:t>2</w:t></w:r><w:r><w:fldChar w:fldCharType="end"/></w:r></w:p></w:ftr>'
Write-ZipText $zip "word/footer1.xml" $footer

$rels = Read-ZipText $zip "word/_rels/document.xml.rels"
if (-not $rels.Contains("footer1.xml")) {
    $rel = '<Relationship Id="rIdFooter9" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer" Target="footer1.xml"/>'
    $rels = $rels.Replace('</Relationships>', $rel + '</Relationships>')
    Write-ZipText $zip "word/_rels/document.xml.rels" $rels
}

$ct = Read-ZipText $zip "[Content_Types].xml"
if (-not $ct.Contains("footer1.xml")) {
    $ov = '<Override PartName="/word/footer1.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml"/>'
    $ct = $ct.Replace('</Types>', $ov + '</Types>')
    Write-ZipText $zip "[Content_Types].xml" $ct
}

$settings = Read-ZipText $zip "word/settings.xml"
if (-not $settings.Contains("updateFields")) {
    $settings = $settings.Replace('</w:settings>', '<w:updateFields w:val="true"/></w:settings>')
    Write-ZipText $zip "word/settings.xml" $settings
}

$zip.Dispose()

Copy-Item $outDocx $outPath -Force
"SAVED:" + $outPath
"BYTES:" + (Get-Item $outPath).Length
