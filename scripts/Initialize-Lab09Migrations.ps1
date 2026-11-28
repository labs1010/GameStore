param([ValidateSet('Identity','IdentityServer','Both')][string]$Mode='Both')
. "$PSScriptRoot/Common.ps1"
Push-Location $Root
try {
 Invoke-Checked dotnet @('tool','restore')
 if($Mode -in 'Identity','Both'){
   $p='Services/Auth/Auth.Api'
   if(-not (Get-ChildItem "$p/Migrations" -Filter '*ModelSnapshot.cs' -ErrorAction SilentlyContinue)){Invoke-Checked dotnet @('ef','migrations','add','InitialIdentity','--project',$p,'--startup-project',$p,'--context','ApplicationDbContext','--output-dir','Migrations','--','--design-only')}
 }
 if($Mode -in 'IdentityServer','Both'){
   $p='Platform.IdentityServer';$old=$env:ConnectionStrings__IdentityServerDb;$oldEnv=$env:ASPNETCORE_ENVIRONMENT
   $env:ConnectionStrings__IdentityServerDb='Server=localhost;Database=IdentityServerDb;Integrated Security=True;TrustServerCertificate=True';$env:ASPNETCORE_ENVIRONMENT='Development'
   try {foreach($context in 'ApplicationDbContext','ConfigurationDbContext','PersistedGrantDbContext'){
     if(-not (Get-ChildItem "$p/Migrations/$context" -Filter '*ModelSnapshot.cs' -ErrorAction SilentlyContinue)){Invoke-Checked dotnet @('ef','migrations','add',"Initial$context",'--project',$p,'--startup-project',$p,'--context',$context,'--output-dir',"Migrations/$context",'--','--design-only')}
     Invoke-Checked dotnet @('ef','migrations','has-pending-model-changes','--project',$p,'--startup-project',$p,'--context',$context,'--','--design-only')
   }}finally{$env:ConnectionStrings__IdentityServerDb=$old;$env:ASPNETCORE_ENVIRONMENT=$oldEnv}
 }
}finally{Pop-Location}
