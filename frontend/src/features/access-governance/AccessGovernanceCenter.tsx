import { useEffect, useState } from 'react';
import { Fingerprint, KeyRound, Network, RefreshCw, ShieldCheck, Trash2 } from 'lucide-react';
import './access-governance.css';

type Device={id:string;deviceName:string;lastIpAddress?:string;createdAtUtc:string;lastSeenAtUtc:string;expiresAtUtc?:string};
type Policy={requireMfaForAdmins:boolean;requireStepUpForSensitiveOperations:boolean;sessionIdleMinutes:number;maximumSessionHours:number;allowedIpRanges:string[]};
const API=import.meta.env.VITE_API_URL??'https://localhost:7001';
export default function AccessGovernanceCenter({language}:{language:'fa'|'en'}){
 const fa=language==='fa';const companyId=sessionStorage.getItem('ashkan.activeCompanyId')??'';
 const token=sessionStorage.getItem('ashkan.accessToken')??'';const headers={Authorization:`Bearer ${token}`,'Content-Type':'application/json'};
 const [policy,setPolicy]=useState<Policy>({requireMfaForAdmins:true,requireStepUpForSensitiveOperations:true,sessionIdleMinutes:60,maximumSessionHours:12,allowedIpRanges:[]});
 const [devices,setDevices]=useState<Device[]>([]);const [ipText,setIpText]=useState('');const [deviceName,setDeviceName]=useState('');const [password,setPassword]=useState('');const [mfa,setMfa]=useState('');const [purpose,setPurpose]=useState('Sensitive financial operation');const [grant,setGrant]=useState('');const [message,setMessage]=useState('');const [busy,setBusy]=useState(false);
 const base=`${API}/api/companies/${companyId}/access-governance`;
 async function load(){setBusy(true);setMessage('');try{const [p,d]=await Promise.all([fetch(`${base}/policy`,{headers}),fetch(`${base}/devices`,{headers})]);if(!p.ok||!d.ok)throw new Error();const v=await p.json();setPolicy({requireMfaForAdmins:v.requireMfaForAdmins,requireStepUpForSensitiveOperations:v.requireStepUpForSensitiveOperations,sessionIdleMinutes:v.sessionIdleMinutes,maximumSessionHours:v.maximumSessionHours,allowedIpRanges:v.allowedIpRanges??[]});setDevices(await d.json())}catch{setMessage(fa?'دریافت سیاست‌ها یا دستگاه‌ها ناموفق بود.':'Could not load access policy or devices.')}finally{setBusy(false)}}
 useEffect(()=>{if(companyId)void load()},[companyId]);
 async function save(){const r=await fetch(`${base}/policy`,{method:'PUT',headers,body:JSON.stringify({...policy,allowedIpRanges:ipText.split(/\r?\n/).map(x=>x.trim()).filter(Boolean)})});setMessage(r.ok?(fa?'سیاست امنیتی ذخیره شد.':'Security policy saved.'):(fa?'ذخیره سیاست ناموفق بود؛ دسترسی مدیر شرکت و CIDRها را بررسی کنید.':'Save failed; verify CompanyAdmin access and CIDR ranges.'));if(r.ok)await load()}
 async function trust(){const r=await fetch(`${base}/devices`,{method:'POST',headers,body:JSON.stringify({deviceName})});setMessage(r.ok?(fa?'دستگاه برای این مرورگر ثبت شد.':'This browser was registered.'):(fa?'ثبت دستگاه ناموفق بود.':'Device registration failed.'));if(r.ok){setDeviceName('');await load()}}
 async function revoke(id:string){const r=await fetch(`${base}/devices/${id}`,{method:'DELETE',headers});if(r.ok)await load()}
 async function verify(){const r=await fetch(`${base}/step-up/verify`,{method:'POST',headers,body:JSON.stringify({password,twoFactorCode:mfa||null,purpose})});const d=await r.json();if(!r.ok){setMessage(d.message??'Verification failed');return}setGrant(d.grantToken);setPassword('');setMfa('');setMessage(fa?'تأیید مجدد انجام شد؛ مجوز ۵ دقیقه اعتبار دارد.':'Re-authenticated. Grant expires in 5 minutes.')}
 async function consume(){const r=await fetch(`${base}/step-up/consume`,{method:'POST',headers,body:JSON.stringify({grantToken:grant,purpose})});const d=await r.json();setMessage(d.valid?(fa?'مجوز یک‌بارمصرف با موفقیت مصرف شد.':'One-time grant consumed.'):(fa?'مجوز نامعتبر یا منقضی است.':'Grant is invalid or expired.'));if(d.valid)setGrant('')}
 return <section className="access-governance" dir={fa?'rtl':'ltr'}>
  <header className="ag-head"><div><span>ZERO TRUST · ACCESS GOVERNANCE</span><h1>{fa?'حاکمیت دسترسی و اعتماد صفر':'Zero Trust & Access Governance'}</h1><p>{fa?'سیاست‌های دسترسی، دستگاه‌های مورد اعتماد و تأیید مجدد هویت':'Manage access policy, browser trust and step-up verification.'}</p></div><button onClick={()=>void load()}><RefreshCw size={16}/>{fa?'بروزرسانی':'Refresh'}</button></header>
  {message&&<div className="ag-message">{message}</div>}
  <div className="ag-grid">
   <article className="ag-card"><div className="ag-title"><ShieldCheck/><h2>{fa?'سیاست امنیت شرکت':'Company security policy'}</h2></div>
    <label className="ag-check"><input type="checkbox" checked={policy.requireMfaForAdmins} onChange={e=>setPolicy({...policy,requireMfaForAdmins:e.target.checked})}/>{fa?'الزام MFA برای مدیران':'Require MFA for administrators'}</label>
    <label className="ag-check"><input type="checkbox" checked={policy.requireStepUpForSensitiveOperations} onChange={e=>setPolicy({...policy,requireStepUpForSensitiveOperations:e.target.checked})}/>{fa?'الزام تأیید مجدد برای عملیات حساس':'Require step-up for sensitive operations'}</label>
    <label>{fa?'حداکثر بیکاری نشست (دقیقه)':'Session idle limit (minutes)'}<input type="number" min="5" max="1440" value={policy.sessionIdleMinutes} onChange={e=>setPolicy({...policy,sessionIdleMinutes:Number(e.target.value)})}/></label>
    <label>{fa?'حداکثر عمر نشست (ساعت)':'Maximum session age (hours)'}<input type="number" min="1" max="72" value={policy.maximumSessionHours} onChange={e=>setPolicy({...policy,maximumSessionHours:Number(e.target.value)})}/></label>
    <label>{fa?'محدوده‌های مجاز IP (هر خط یک CIDR)':'Allowed IP ranges (one CIDR per line)'}<textarea rows={3} value={ipText||policy.allowedIpRanges.join('\n')} onChange={e=>setIpText(e.target.value)} placeholder="192.0.2.0/24"/></label>
    <button className="ag-primary" onClick={()=>void save()}>{fa?'ذخیره سیاست':'Save policy'}</button>
   </article>
   <article className="ag-card"><div className="ag-title"><Fingerprint/><h2>{fa?'دستگاه‌های مورد اعتماد':'Trusted devices'}</h2></div><p>{fa?'ثبت این مرورگر با کوکی امن و HttpOnly؛ اعتبار ۹۰ روزه':'Register this browser using a secure HttpOnly cookie; 90-day expiry.'}</p><div className="ag-inline"><input value={deviceName} onChange={e=>setDeviceName(e.target.value)} placeholder={fa?'نام دستگاه':'Device name'}/><button onClick={()=>void trust()} disabled={deviceName.trim().length<2}>{fa?'ثبت دستگاه':'Trust device'}</button></div>
    {devices.map(d=><div className="ag-device" key={d.id}><div><b>{d.deviceName}</b><small>{d.lastIpAddress??'IP —'} · {new Date(d.lastSeenAtUtc).toLocaleString(fa?'fa-IR':'en-GB')}</small></div><button onClick={()=>void revoke(d.id)} aria-label="Revoke"><Trash2 size={16}/></button></div>)}
    {!devices.length&&<p>{fa?'دستگاه ثبت‌شده‌ای وجود ندارد.':'No trusted devices registered.'}</p>}
   </article>
   <article className="ag-card"><div className="ag-title"><KeyRound/><h2>{fa?'تأیید مجدد هویت':'Step-up authentication'}</h2></div><p>{fa?'برای دریافت مجوز یک‌بارمصرف پنج‌دقیقه‌ای، رمز عبور و در صورت فعال بودن MFA کد Authenticator را وارد کنید.':'Re-enter your password and, if enabled, your authenticator code to issue a five-minute one-time grant.'}</p>
    <label>{fa?'هدف عملیات':'Purpose'}<input value={purpose} onChange={e=>setPurpose(e.target.value)}/></label><label>{fa?'گذرواژه':'Password'}<input type="password" value={password} onChange={e=>setPassword(e.target.value)}/></label><label>{fa?'کد MFA (در صورت فعال بودن)':'MFA code (if enabled)'}<input value={mfa} onChange={e=>setMfa(e.target.value)} inputMode="numeric" maxLength={6}/></label><button className="ag-primary" onClick={()=>void verify()} disabled={!password||purpose.trim().length<3}>{fa?'تأیید هویت':'Verify identity'}</button>
    {grant&&<div className="ag-grant"><small>{fa?'توکن موقت؛ آن را محرمانه نگه دارید':'Temporary grant; keep it secret'}</small><code>{grant}</code><button onClick={()=>void consume()}>{fa?'مصرف مجوز آزمایشی':'Consume one-time grant'}</button></div>}
   </article>
  </div>
  <p className="ag-note">{fa?'توجه: سیاست IP و زمان نشست در این فاز ذخیره و قابل مدیریت‌اند، اما هنوز به middleware سراسری برای رد خودکار درخواست‌ها متصل نشده‌اند. مجوز Step-up نیز هنوز به عملیات مالی موجود متصل نیست و باید در فاز بعد به نقاط حساس وصل شود.':'Note: IP and session limits are stored as governance policy but are not yet enforced by global middleware. Step-up grants are issued and consumable, but existing financial operations are not yet wired to require them.'}</p>
 </section>;
}
