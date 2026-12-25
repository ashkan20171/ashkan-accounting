import { useCallback, useEffect, useMemo, useState } from 'react';
import { Activity, AlertTriangle, CheckCircle2, Clock3, RefreshCw, ShieldAlert, ShieldCheck, Siren } from 'lucide-react';
import './security-operations.css';

type Language = 'fa' | 'en';
type Overview = { days:number; totals:{events:number;denied:number;detected:number;openIncidents:number;criticalIncidents:number;detectionRuns:number}; daily:{date:string;total:number;denied:number;detected:number}[]; severity:{severity:string;count:number}[]; latestIncidents:{id:string;title:string;severity:string;status:string;createdAtUtc:string}[] };
type Incident = {id:string;title:string;severity:string;status:string;assignedTo?:string|null;resolutionNote?:string|null;createdAtUtc:string};
const apiBase = (import.meta as any).env?.VITE_API_BASE_URL ?? '';
const token = () => sessionStorage.getItem('ashkan.accessToken') ?? '';
const companyId = () => sessionStorage.getItem('ashkan.companyId') ?? sessionStorage.getItem('ashkan.activeCompanyId') ?? '';
async function request<T>(path:string, init:RequestInit={}):Promise<T>{
  const response=await fetch(`${apiBase}${path}`,{...init,headers:{'Content-Type':'application/json',Authorization:`Bearer ${token()}`,...init.headers}});
  if(!response.ok) throw new Error(`HTTP ${response.status}`);
  return response.status===204 ? undefined as T : response.json();
}
export default function SecurityOperationsCenter({language}:{language:Language}){
  const fa=language==='fa'; const id=companyId();
  const [days,setDays]=useState(30); const [data,setData]=useState<Overview|null>(null);
  const [incidents,setIncidents]=useState<Incident[]>([]); const [busy,setBusy]=useState(false); const [error,setError]=useState('');
  const [selected,setSelected]=useState('Open'); const [working,setWorking]=useState<string|null>(null);
  const load=useCallback(async()=>{
    if(!id){setError(fa?'شناسه شرکت فعال در نشست پیدا نشد.':'Active company ID was not found in the session.');return;}
    setBusy(true);setError('');
    try{
      const [overview,items]=await Promise.all([
        request<Overview>(`/api/companies/${id}/security-operations/dashboard?days=${days}`),
        request<Incident[]>(`/api/companies/${id}/security-operations/incidents?status=${selected}`)
      ]);
      setData(overview);setIncidents(items);
    }catch(e){setError(fa?'دریافت اطلاعات امنیتی ناموفق بود. دسترسی مدیر شرکت و API را بررسی کن.':'Could not load security operations. Check CompanyAdmin access and API availability.');}
    finally{setBusy(false);}
  },[id,days,selected,fa]);
  useEffect(()=>{void load();},[load]);
  const maxDaily=useMemo(()=>Math.max(1,...(data?.daily.map(x=>x.total)??[])),[data]);
  const update=async(item:Incident,status:string)=>{
    setWorking(item.id);setError('');
    try{
      await request(`/api/companies/${id}/security-operations/incidents/${item.id}`,{method:'PATCH',body:JSON.stringify({status,assignedTo:item.assignedTo??null,resolutionNote:item.resolutionNote??(status==='Resolved'?'Reviewed by security operations':'')})});
      await load();
    }catch{setError(fa?'به‌روزرسانی پرونده انجام نشد.':'Incident update failed.');}
    finally{setWorking(null);}
  };
  const labels=fa?{title:'مرکز عملیات امنیتی',sub:'پایش رخدادها، بررسی تهدیدها و مدیریت پرونده‌های امنیتی',events:'کل رخدادها',denied:'دسترسی‌های ردشده',detected:'تهدیدهای شناسایی‌شده',open:'پرونده‌های باز',critical:'پرونده‌های بحرانی',runs:'اجرای تحلیل',trend:'روند رخدادهای امنیتی',cases:'پرونده‌های امنیتی',refresh:'بروزرسانی',loading:'در حال دریافت اطلاعات...',empty:'پرونده‌ای برای این وضعیت وجود ندارد.',error:'خطا',investigate:'در حال بررسی',resolve:'حل‌شده',openStatus:'باز',all:'همه',period:'روز گذشته'}:
    {title:'Security Operations Center',sub:'Monitor events, investigate threats and manage security incidents',events:'Total events',denied:'Access denials',detected:'Threats detected',open:'Open incidents',critical:'Critical incidents',runs:'Detection runs',trend:'Security event trend',cases:'Security incidents',refresh:'Refresh',loading:'Loading security data...',empty:'No incidents for this status.',error:'Error',investigate:'Investigating',resolve:'Resolved',openStatus:'Open',all:'All',period:'days'};
  const severityLabel=(v:string)=>fa?({Low:'کم',Medium:'متوسط',High:'زیاد',Critical:'بحرانی'}[v]??v):v;
  return <section className="soc-page" dir={fa?'rtl':'ltr'}>
    <header className="soc-header"><div><span className="soc-eyebrow"><span/>SECURITY OPERATIONS</span><h1>{labels.title}</h1><p>{labels.sub}</p></div><div className="soc-actions"><select value={days} onChange={e=>setDays(Number(e.target.value))}><option value={7}>7 {labels.period}</option><option value={30}>30 {labels.period}</option><option value={90}>90 {labels.period}</option></select><button onClick={()=>void load()} disabled={busy}><RefreshCw size={16}/>{labels.refresh}</button></div></header>
    {error&&<div className="soc-error"><AlertTriangle size={18}/>{error}</div>}
    {busy&&!data?<div className="soc-loading"><RefreshCw className="soc-spin"/>{labels.loading}</div>:<>
      <div className="soc-kpis">
        {[{label:labels.events,value:data?.totals.events??0,icon:Activity,tone:'blue'},{label:labels.denied,value:data?.totals.denied??0,icon:ShieldAlert,tone:'orange'},{label:labels.detected,value:data?.totals.detected??0,icon:Siren,tone:'red'},{label:labels.open,value:data?.totals.openIncidents??0,icon:AlertTriangle,tone:'purple'},{label:labels.critical,value:data?.totals.criticalIncidents??0,icon:ShieldAlert,tone:'red'},{label:labels.runs,value:data?.totals.detectionRuns??0,icon:Clock3,tone:'green'}].map(x=><article className="soc-kpi" key={x.label}><span className={`soc-kpi-icon ${x.tone}`}><x.icon size={19}/></span><span>{x.label}</span><strong>{x.value.toLocaleString(fa?'fa-IR':'en-US')}</strong></article>)}
      </div>
      <article className="soc-panel"><div className="soc-panel-head"><div><h2>{labels.trend}</h2><p>{days} {labels.period}</p></div><div className="soc-legend"><span><i className="denied"/> {labels.denied}</span><span><i className="detected"/> {labels.detected}</span></div></div>
        <div className="soc-bars">{(data?.daily??[]).map((d,i)=><div className="soc-bar-group" key={`${d.date}-${i}`} title={`${d.date}: ${d.total}`}><div className="soc-bar-stack"><i className="detected" style={{height:`${Math.max(2,d.detected/maxDaily*100)}%`}}/><i className="denied" style={{height:`${Math.max(2,d.denied/maxDaily*100)}%`}}/></div><small>{new Date(d.date).toLocaleDateString(fa?'fa-IR':'en-US',{month:'numeric',day:'numeric'})}</small></div>)}
        {!data?.daily.length&&<p className="soc-empty">{labels.empty}</p>}</div>
      </article>
      <article className="soc-panel"><div className="soc-panel-head"><div><h2>{labels.cases}</h2><p>{data?.totals.openIncidents??0} {labels.open}</p></div><select value={selected} onChange={e=>setSelected(e.target.value)}><option value="Open">{labels.openStatus}</option><option value="Investigating">{labels.investigate}</option><option value="Resolved">{labels.resolve}</option></select></div>
        <div className="soc-incident-list">{incidents.map(item=><div className="soc-incident" key={item.id}><div className="soc-incident-main"><span className={`soc-severity ${item.severity.toLowerCase()}`}>{severityLabel(item.severity)}</span><strong>{item.title}</strong><small>{new Date(item.createdAtUtc).toLocaleString(fa?'fa-IR':'en-US')}</small></div><div className="soc-incident-actions">{item.status!=='Investigating'&&item.status!=='Resolved'&&<button disabled={working===item.id} onClick={()=>void update(item,'Investigating')}>{labels.investigate}</button>}{item.status!=='Resolved'&&<button className="resolve" disabled={working===item.id} onClick={()=>void update(item,'Resolved')}><CheckCircle2 size={15}/>{labels.resolve}</button>}</div></div>)}
          {!incidents.length&&<p className="soc-empty">{labels.empty}</p>}</div>
      </article>
    </>}
  </section>;
}
