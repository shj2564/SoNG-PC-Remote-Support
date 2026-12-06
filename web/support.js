"use strict";
const q=new URLSearchParams(location.search);
const t=q.get("invite");
const a=document.getElementById("start");
const notice=document.getElementById("notice");
const release=document.getElementById("release");
if(t&&/^[a-f0-9]{32}$/.test(t)) a.href="api/launcher?invite="+encodeURIComponent(t);
a.addEventListener("click",()=>{
  notice.textContent="다운로드를 시작했습니다. 완료되면 브라우저 오른쪽 위 다운로드 목록에서 ‘파일 열기’를 한 번 눌러 주세요.";
});
fetch("release.json",{cache:"no-store"}).then(r=>r.ok?r.json():Promise.reject()).then(x=>{
  const signed=x.signed?"서명됨":"미서명";
  release.textContent=`현재 배포: ${x.version} · ${signed} · SHA-256 ${String(x.client_sha256||"").slice(0,12)}…`;
}).catch(()=>{release.textContent="현재 배포 정보 확인 불가";});
