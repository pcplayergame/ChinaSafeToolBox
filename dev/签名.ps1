param([string[]]$Files)
$ErrorActionPreference = 'Stop'
$pwd = ConvertTo-SecureString "pcplayergamesetup" -AsPlainText -Force
$cert = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new(
    "D:\Users\nsk39\Documents\File-Clean-Tool\PCGame签名.pfx", $pwd,
    [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]"Exportable,PersistKeySet")
"签名者: " + $cert.Subject + "  私钥: " + $cert.HasPrivateKey

foreach ($f in $Files) {
    $r = $null
    try {
        $r = Set-AuthenticodeSignature -FilePath $f -Certificate $cert -HashAlgorithm SHA256 `
             -TimestampServer "http://timestamp.digicert.com" -ErrorAction Stop
    } catch {
        $r = Set-AuthenticodeSignature -FilePath $f -Certificate $cert -HashAlgorithm SHA256 -ErrorAction Stop
    }
    "{0}  ->  {1}" -f (Split-Path $f -Leaf), $r.Status
}
