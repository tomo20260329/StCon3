param(
    [string]$IconPath = (Join-Path $PSScriptRoot 'StudyControl3\Assets\my-icon.ico'),
    [string]$Version = '1.6.2'
)

$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw 'Version must use the major.minor.patch format, for example 1.6.2.'
}
$assemblyVersion = "$Version.0"

$root = $PSScriptRoot
$project = Join-Path $root 'StudyControl3\StudyControl3.csproj'
$publishDirectory = Join-Path $root 'publish'
$installerScript = Join-Path $root 'installer\StudyControl3.iss'

if (-not [System.IO.Path]::IsPathRooted($IconPath)) {
    $IconPath = Join-Path $root $IconPath
}
if (-not (Test-Path -LiteralPath $IconPath -PathType Leaf)) {
    throw "Icon file not found: $IconPath"
}
if ([System.IO.Path]::GetExtension($IconPath) -ine '.ico') {
    throw 'The icon file must use the .ico format.'
}
$IconPath = (Resolve-Path -LiteralPath $IconPath).Path
$temporaryIconPath = Join-Path $env:TEMP "StudyControl3-$([Guid]::NewGuid().ToString('N')).ico"

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class StudyControl3IconBuilder
{
	public static void CreateMultiResolutionIcon(string sourcePath, string targetPath)
	{
		int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
		byte[][] images = new byte[sizes.Length][];
		using (Image source = Image.FromFile(sourcePath))
		{
			for (int i = 0; i < sizes.Length; i++)
			{
				int size = sizes[i];
				using (Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb))
				using (Graphics graphics = Graphics.FromImage(bitmap))
				using (MemoryStream imageStream = new MemoryStream())
				{
					graphics.Clear(Color.Transparent);
					graphics.CompositingMode = CompositingMode.SourceCopy;
					graphics.CompositingQuality = CompositingQuality.HighQuality;
					graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
					graphics.SmoothingMode = SmoothingMode.HighQuality;
					graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
					graphics.DrawImage(source, new Rectangle(0, 0, size, size));
					bitmap.Save(imageStream, ImageFormat.Png);
					images[i] = imageStream.ToArray();
				}
			}
		}

		using (FileStream stream = File.Create(targetPath))
		using (BinaryWriter writer = new BinaryWriter(stream))
		{
			writer.Write((ushort)0);
			writer.Write((ushort)1);
			writer.Write((ushort)sizes.Length);
			int dataOffset = 6 + sizes.Length * 16;
			for (int i = 0; i < sizes.Length; i++)
			{
				int size = sizes[i];
				writer.Write((byte)(size == 256 ? 0 : size));
				writer.Write((byte)(size == 256 ? 0 : size));
				writer.Write((byte)0);
				writer.Write((byte)0);
				writer.Write((ushort)1);
				writer.Write((ushort)32);
				writer.Write((uint)images[i].Length);
				writer.Write((uint)dataOffset);
				dataOffset += images[i].Length;
			}
			foreach (byte[] image in images)
			{
				writer.Write(image);
			}
		}
	}
}
'@

try {
	[StudyControl3IconBuilder]::CreateMultiResolutionIcon($IconPath, $temporaryIconPath)
	if (Test-Path -LiteralPath $publishDirectory) {
		Remove-Item -LiteralPath $publishDirectory -Recurse -Force
	}

	Write-Host "Publishing StudyControl3 $Version as a self-contained Windows x64 application with multi-resolution icon from: $IconPath"
	& dotnet publish $project -c Release -r win-x64 --self-contained true -o $publishDirectory "-p:ApplicationIcon=$temporaryIconPath" "-p:Version=$Version" "-p:AssemblyVersion=$assemblyVersion" "-p:FileVersion=$assemblyVersion"
	if ($LASTEXITCODE -ne 0) {
		throw "dotnet publish failed with exit code $LASTEXITCODE."
	}

	$compiler = (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
if (-not $compiler) {
	$candidates = @(
		'C:\Program Files (x86)\Inno Setup 7\ISCC.exe',
		'C:\Program Files\Inno Setup 7\ISCC.exe',
		'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
		'C:\Program Files\Inno Setup 6\ISCC.exe',
		"$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe",
		"$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
	)
	$compiler = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}

	if (-not $compiler) {
		throw 'The app was published to .\publish, but the Inno Setup compiler (ISCC.exe) was not found. Install Inno Setup 6 or 7, then run this script again to create .\dist\StudyControl3-Setup.exe.'
	}

	Write-Host "Building Japanese installer $Version..."
	& $compiler "/DPublishDir=$publishDirectory" "/DSetupIconPath=$temporaryIconPath" "/DMyAppVersion=$Version" $installerScript
	if ($LASTEXITCODE -ne 0) {
		throw "Inno Setup compiler failed with exit code $LASTEXITCODE."
	}

	Write-Host "Installer created: $(Join-Path $root 'dist\StudyControl3-Setup.exe')"
}
finally {
	if (Test-Path -LiteralPath $temporaryIconPath) {
		Remove-Item -LiteralPath $temporaryIconPath -Force
	}
}
