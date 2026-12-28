#Signs AdvancedDataGridView.dll to give it a strong name
$key = Import-StrongNameKeyPair -KeyFile AdventureWorks.snk;
#write-host $key.PublicKey;
dir ..\Lib\AdvancedDataGridView.dll | where { -not (test-strongname $_) } | set-strongname -keypair $key -verbose;
dir -rec ..\Lib\TabStrip.dll | where { -not (test-strongname $_) } | set-strongname -keypair $key -verbose;
