$ErrorActionPreference = 'Stop'
$dir = "D:\Users\nsk39\Documents\File-Clean-Tool"

# 用传统的 CryptoAPI 提供程序生成，保证 Set-AuthenticodeSignature / 安装包签名可用
$cert = New-SelfSignedCertificate -Type CodeSigningCert `
    -Subject "CN=PC Player Game, O=PC Player Game, C=CN" `
    -KeyAlgorithm RSA -KeyLength 2048 -HashAlgorithm SHA256 `
    -Provider "Microsoft Enhanced RSA and AES Cryptographic Provider" `
    -KeySpec Signature -KeyExportPolicy Exportable `
    -CertStoreLocation "Cert:\CurrentUser\My" `
    -NotAfter (Get-Date).AddYears(10)

$pwd = ConvertTo-SecureString "pcplayergamesetup" -AsPlainText -Force
Export-PfxCertificate -Cert $cert -FilePath "$dir\PCGame签名.pfx" -Password $pwd | Out-Null
Export-Certificate -Cert $cert -FilePath "$dir\PCGame签名.cer" -Type CERT | Out-Null

"Subject   : " + $cert.Subject
"Thumbprint: " + $cert.Thumbprint
"NotAfter  : " + $cert.NotAfter
Get-ChildItem "$dir\PCGame签名.pfx", "$dir\PCGame签名.cer" | ForEach-Object { $_.Name + "  " + $_.Length + " B" }
