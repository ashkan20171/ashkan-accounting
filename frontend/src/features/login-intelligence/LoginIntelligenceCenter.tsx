import { useEffect, useState } from 'react';
import { Activity, AlertTriangle, CheckCircle2, Clock3, RefreshCw, ShieldAlert } from 'lucide-react';
import './login-intelligence.css';

type EventRow = { id:string; occurredAtUtc:string; outcome:string; reason:string; ipAddress?:string; userAgent?:string; riskScore:number; isNewIp:boolean };
type Overview = { total:number; failed:number; successful:number; newIp:number; highRisk:number; latest:EventRow[] };
const API = import.meta.env.VITE_API_URL ?? 'https://localhost:7001';

export default function LoginIntelligenceCenter({language}:{language:'fa'|'en'}) {
 const fa=language==='fa'; const [days,setDays]=useState(30); const [data,setData]=useState<Overview|null>(null);
 const [events,setEvents]=useState<EventRow[]>([]); const [outcome,setOutcome]=useState(''); const [busy,setBusy]=useState(false); const [error,setError]=useState('');
 const headers={Authorization:`Bearer ${sessionStorage.getItem('ashkan.accessToken')??''}`};
 async function load(){setBusy(true);setError('');try{
   const [a,b]=await Promise.all([fetch(`${API}/api/account/login-intelligence/overview?days=${days}`,{headers}),fetch(`${API}/api/account/login-intelligence/events?days=${days}&page=1&pageSize=50${outcome?`&outcome=${outcome}`:''}`,{headers})]);
   if(!a.ok||!b.ok)throw new Error();setData(await a.json());const d=await b.json();setEvents(d.items??[]);
 }catch{setError(fa?'بارگذاری اطلاعات امنیت ورود ناموفق بود.':'Unable to load login security data.')}finally{setBusy(false)}}
 useEffect(()=>{void load()},[days,outcome]);
 const cards=[{label:fa?'کل رویدادها':'Total events',value:data?.total??0,icon:Activity},{label:fa?'ورود موفق':'Successful',value:data?.successful??0,icon:CheckCircle2},{label:fa?'ورود ناموفق':'Failed',value:data?.failed??0,icon:AlertTriangle},{label:fa?'IP جدید':'New IP',value:data?.newIp??0,icon:ShieldAlert},{label:fa?'ریسک بالا':'High risk',value:data?.highRisk??0,icon:Clock3}];
 return <section className="login-intel" dir={fa?'rtl':'ltr'}>
  <header className="login-intel-head"><div><span>{fa?'مرکز هوشمندی ورود':'LOGIN INTELLIGENCE'}</span><h1>{fa?'تحلیل امنیت ورود':'Login Security Intelligence'}</h1><p>{fa?'تاریخچه ورودها و رخدادهای مشکوک حساب شما':'Review sign-in history and potentially unusual activity.'}</p></div><div className="login-intel-actions"><select value={days} onChange={e=>setDays(Number(e.target.value))}><option value={7}>{fa?'۷ روز':'7 days'}</option><option value={30}>{fa?'۳۰ روز':'30 days'}</option><option value={90}>{fa?'۹۰ روز':'90 days'}</option></select><button onClick={()=>void load()}><RefreshCw size={16}/>{fa?'بروزرسانی':'Refresh'}</button></div></header>
  {error&&<div className="login-intel-error">{error}</div>}
  <div className="login-intel-kpis">{cards.map(c=><article key={c.label}><c.icon/><span>{c.label}</span><b>{c.value}</b></article>)}</div>
  <article className="login-intel-table"><div className="login-intel-table-head"><h2>{fa?'تاریخچه رویدادهای ورود':'Sign-in event history'}</h2><select value={outcome} onChange={e=>setOutcome(e.target.value)}><option value="">{fa?'همه رویدادها':'All events'}</option><option value="Succeeded">{fa?'موفق':'Succeeded'}</option><option value="Failed">{fa?'ناموفق':'Failed'}</option></select></div>
   {busy?<p>{fa?'در حال بارگذاری…':'Loading…'}</p>:events.length===0?<p>{fa?'رویدادی برای نمایش وجود ندارد.':'No sign-in events found.'}</p>:events.map(x=><div className="login-intel-row" key={x.id}><div><b>{x.outcome==='Succeeded'?(fa?'ورود موفق':'Successful sign-in'):(fa?'ورود ناموفق':'Failed sign-in')}</b><small>{new Date(x.occurredAtUtc).toLocaleString(fa?'fa-IR':'en-GB')} · {x.ipAddress??'IP —'}</small><small>{x.reason} {x.isNewIp?' · '+(fa?'IP جدید':'New IP'):''}</small></div><span className={x.riskScore>=60?'risk-high':x.riskScore>=30?'risk-medium':'risk-low'}>{fa?'ریسک':'Risk'}: {x.riskScore}/100</span></div>)}
  </article>
  <p className="login-intel-note">{fa?'امتیاز ریسک بر اساس قواعد داخلی و داده‌های ثبت‌شده محاسبه می‌شود؛ موقعیت جغرافیایی یا هویت واقعی دستگاه از آن استنباط نمی‌شود.':'Risk scores are rule-based heuristics. They do not establish geographic location or prove device identity.'}</p>
 </section>;
}
