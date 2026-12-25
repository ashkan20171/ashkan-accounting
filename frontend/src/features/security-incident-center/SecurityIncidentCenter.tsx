import { useCallback, useEffect, useMemo, useState } from 'react';
import { AlertTriangle, CalendarClock, CheckCircle2, Clock3, FilePlus2, MessageSquare, RefreshCw, ShieldAlert, UserRound, X } from 'lucide-react';
import './security-incident-center.css';

type Language='fa'|'en';
type Incident={id:string;title:string;severity:string;status:string;assignedTo?:string|null;resolutionNote?:string|null;createdAtUtc:string;updatedAtUtc:string;resolvedAtUtc?:string|null;dueAtUtc?:string|null;firstResponseAtUtc?:string|null};
type SlaPolicy={warningLeadHours:number;escalateAfterOverdueHours:number;notifyCompanyAdmins:boolean;autoEscalateSeverity:boolean};
type SlaOverview={active:number;dueSoon:number;overdue:number;missingDueDate:number;responded:number};
type ActivityRow={id:string;activityType:string;content:string;actorUserId:string;createdAtUtc:string};
const API=import.meta.env.VITE_API_URL??'https://localhost:7001';
const companyId=()=>sessionStorage.getItem('ashkan.companyId')??sessionStorage.getItem('ashkan.activeCompanyId')??'';
async function req<T>(path:string,init:RequestInit={}):Promise<T>{const r=await fetch(`${API}${path}`,{...init,headers:{'Content-Type':'application/json',Authorization:`Bearer ${sessionStorage.getItem('ashkan.accessToken')??''}`,...(init.headers??{})}});if(!r.ok)throw new Error(`HTTP ${r.status}`);return r.status===204?undefined as T:r.json();}

export default function SecurityIncidentCenter({language}:{language:Language}){
 const fa=language==='fa';const cid=companyId();
 const [items,setItems]=useState<Incident[]>([]);const [selected,setSelected]=useState<Incident|null>(null);
 const [activities,setActivities]=useState<ActivityRow[]>([]);const [status,setStatus]=useState('Open');const [busy,setBusy]=useState(false);const [saving,setSaving]=useState(false);const [error,setError]=useState('');
 const [assigned,setAssigned]=useState('');const [due,setDue]=useState('');const [note,setNote]=useState('');const [activityType,setActivityType]=useState('Comment');const [policy,setPolicy]=useState<SlaPolicy|null>(null);const [sla,setSla]=useState<SlaOverview|null>(null);const [policyBusy,setPolicyBusy]=useState(false);const [content,setContent]=useState('');
 const L=fa?{title:'مرکز مدیریت حوادث امنیتی',sub:'مدیریت پرونده‌ها، مسئول رسیدگی، SLA، شواهد و اقدامات اصلاحی',open:'باز',investigating:'در حال بررسی',resolved:'حل‌شده',refresh:'بروزرسانی',loading:'در حال بارگذاری...',empty:'پرونده‌ای وجود ندارد.',assigned:'مسئول رسیدگی',due:'مهلت رسیدگی',save:'ذخیره تغییرات',activities:'تاریخچه و شواهد',comment:'یادداشت',evidence:'شاهد',decision:'تصمیم',add:'ثبت فعالیت',placeholder:'شرح فعالیت یا شاهد را وارد کن...',select:'یک پرونده را برای مشاهده جزئیات انتخاب کن.',overdue:'مهلت گذشته',onTrack:'در مهلت',response:'اولین پاسخ',severity:'شدت',resolution:'یادداشت حل پرونده',error:'عملیات انجام نشد. مجوز مدیر شرکت و API را بررسی کن.',slaPolicy:'تنظیمات SLA',warningLead:'هشدار پیش از مهلت (ساعت)',escalateAfter:'تشدید پس از تأخیر (ساعت)',notifyAdmins:'اعلان به مدیران شرکت',autoEscalate:'افزایش خودکار شدت حادثه',savePolicy:'ذخیره سیاست',slaOverview:'وضعیت SLA',dueSoon:'نزدیک مهلت',overdueCount:'معوق',missingDue:'بدون مهلت'}:
 {title:'Security Incident Management',sub:'Manage cases, ownership, SLA, evidence and remediation actions',open:'Open',investigating:'Investigating',resolved:'Resolved',refresh:'Refresh',loading:'Loading...',empty:'No incidents found.',assigned:'Assignee',due:'Due date',save:'Save changes',activities:'Timeline & evidence',comment:'Comment',evidence:'Evidence',decision:'Decision',add:'Add activity',placeholder:'Enter an activity note or evidence...',select:'Select an incident to inspect details.',overdue:'Overdue',onTrack:'On track',response:'First response',severity:'Severity',resolution:'Resolution note',error:'Action failed. Check CompanyAdmin permission and API.',slaPolicy:'SLA policy settings',warningLead:'Warning lead (hours)',escalateAfter:'Escalate after overdue (hours)',notifyAdmins:'Notify company administrators',autoEscalate:'Automatically raise incident severity',savePolicy:'Save policy',slaOverview:'SLA overview',dueSoon:'Due soon',overdueCount:'Overdue',missingDue:'Missing due date'};
 const load=useCallback(async()=>{if(!cid){setError(fa?'شناسه شرکت فعال پیدا نشد.':'Active company ID was not found.');return;}setBusy(true);setError('');try{const [rows,p,o]=await Promise.all([
 req<Incident[]>(`/api/companies/${cid}/security-operations/incidents${status?`?status=${status}`:''}`),
 req<SlaPolicy>(`/api/companies/${cid}/security-operations/incident-sla/policy`),
 req<SlaOverview>(`/api/companies/${cid}/security-operations/incident-sla/overview`)
]);setItems(rows);setPolicy(p);setSla(o);if(selected){const current=rows.find(x=>x.id===selected.id);if(current){setSelected(current);setAssigned(current.assignedTo??'');setDue(current.dueAtUtc?current.dueAtUtc.slice(0,16):'');}else setSelected(null);}}catch{setError(L.error);}finally{setBusy(false);}},[cid,status,selected?.id,fa]);
 useEffect(()=>{void load();},[status]);
 const loadActivities=async(id:string)=>{try{setActivities(await req<ActivityRow[]>(`/api/companies/${cid}/security-operations/incidents/${id}/activities`));}catch{setActivities([]);}};
 const choose=async(x:Incident)=>{setSelected(x);setAssigned(x.assignedTo??'');setDue(x.dueAtUtc?x.dueAtUtc.slice(0,16):'');setNote(x.resolutionNote??'');await loadActivities(x.id);};
 const save=async()=>{if(!selected)return;setSaving(true);setError('');try{const updated=await req<Incident>(`/api/companies/${cid}/security-operations/incidents/${selected.id}`,{method:'PATCH',body:JSON.stringify({status:selected.status,assignedTo:assigned||null,resolutionNote:note||null,dueAtUtc:due?new Date(due).toISOString():null})});setSelected({...selected,...updated,assignedTo:assigned,dueAtUtc:due?new Date(due).toISOString():null,resolutionNote:note});await load();}catch{setError(L.error);}finally{setSaving(false);}};
 const addActivity=async()=>{if(!selected||!content.trim())return;setSaving(true);setError('');try{await req(`/api/companies/${cid}/security-operations/incidents/${selected.id}/activities`,{method:'POST',body:JSON.stringify({activityType,content})});setContent('');await loadActivities(selected.id);await load();}catch{setError(L.error);}finally{setSaving(false);}};
 const savePolicy=async()=>{if(!policy)return;setPolicyBusy(true);setError('');try{const p=await req<SlaPolicy>(`/api/companies/${cid}/security-operations/incident-sla/policy`,{method:'PUT',body:JSON.stringify(policy)});setPolicy(p);}catch{setError(L.error);}finally{setPolicyBusy(false);}};
 const counts=useMemo(()=>({open:items.length,critical:items.filter(x=>x.severity==='Critical').length,overdue:items.filter(x=>x.dueAtUtc&&new Date(x.dueAtUtc)<new Date()&&x.status!=='Resolved').length}),[items]);
 const statusName=(s:string)=>s==='Open'?L.open:s==='Investigating'?L.investigating:L.resolved;
 const sevName=(s:string)=>fa?({Low:'کم',Medium:'متوسط',High:'زیاد',Critical:'بحرانی'}[s]??s):s;
 return <section className="sic-page" dir={fa?'rtl':'ltr'}>
  <header className="sic-header"><div><span className="sic-eyebrow"><i/> INCIDENT RESPONSE</span><h1>{L.title}</h1><p>{L.sub}</p></div><div className="sic-actions"><select value={status} onChange={e=>setStatus(e.target.value)}><option value="Open">{L.open}</option><option value="Investigating">{L.investigating}</option><option value="Resolved">{L.resolved}</option><option value="">{fa?'همه وضعیت‌ها':'All statuses'}</option></select><button onClick={()=>void load()} disabled={busy}><RefreshCw size={15}/>{L.refresh}</button></div></header>
  {error&&<div className="sic-error"><AlertTriangle size={16}/>{error}</div>}
  <div className="sic-stats"><article><ShieldAlert/><small>{fa?'پرونده‌های فهرست':'Listed incidents'}</small><b>{counts.open}</b></article><article><AlertTriangle/><small>{fa?'بحرانی':'Critical'}</small><b>{counts.critical}</b></article><article><Clock3/><small>{fa?'دارای تأخیر':'Overdue'}</small><b>{counts.overdue}</b></article></div>
  <article className="sic-panel sic-sla-admin">
   <div className="sic-panel-title"><h2>{L.slaOverview}</h2><CalendarClock size={17}/></div>
   <div className="sic-sla-metrics"><span>{L.dueSoon}: <b>{sla?.dueSoon??0}</b></span><span>{L.overdueCount}: <b>{sla?.overdue??0}</b></span><span>{L.missingDue}: <b>{sla?.missingDueDate??0}</b></span></div>
   {policy&&<><div className="sic-panel-title sic-policy-title"><h3>{L.slaPolicy}</h3></div>
    <div className="sic-policy-grid">
     <label><span>{L.warningLead}</span><input type="number" min="0" max="168" value={policy.warningLeadHours} onChange={e=>setPolicy({...policy,warningLeadHours:Number(e.target.value)})}/></label>
     <label><span>{L.escalateAfter}</span><input type="number" min="0" max="720" value={policy.escalateAfterOverdueHours} onChange={e=>setPolicy({...policy,escalateAfterOverdueHours:Number(e.target.value)})}/></label>
     <label className="sic-toggle"><input type="checkbox" checked={policy.notifyCompanyAdmins} onChange={e=>setPolicy({...policy,notifyCompanyAdmins:e.target.checked})}/>{L.notifyAdmins}</label>
     <label className="sic-toggle"><input type="checkbox" checked={policy.autoEscalateSeverity} onChange={e=>setPolicy({...policy,autoEscalateSeverity:e.target.checked})}/>{L.autoEscalate}</label>
    </div><button className="sic-primary" onClick={()=>void savePolicy()} disabled={policyBusy}>{L.savePolicy}</button>
   </>}
  </article>
  <div className="sic-layout">
   <article className="sic-panel sic-list"><div className="sic-panel-title"><h2>{fa?'پرونده‌ها':'Incident queue'}</h2><span>{items.length}</span></div>
    {busy?<p className="sic-empty">{L.loading}</p>:items.length===0?<p className="sic-empty">{L.empty}</p>:items.map(x=><button key={x.id} className={`sic-row ${selected?.id===x.id?'active':''}`} onClick={()=>void choose(x)}><div className="sic-row-top"><b>{x.title}</b><span className={`sic-severity ${x.severity.toLowerCase()}`}>{sevName(x.severity)}</span></div><div className="sic-row-meta"><span>{statusName(x.status)}</span><span>{new Date(x.createdAtUtc).toLocaleDateString(fa?'fa-IR':'en-GB')}</span>{x.dueAtUtc&&<span className={new Date(x.dueAtUtc)<new Date()&&x.status!=='Resolved'?'late':''}>{new Date(x.dueAtUtc).toLocaleDateString(fa?'fa-IR':'en-GB')}</span>}</div></button>)}
   </article>
   <article className="sic-panel sic-detail">
    {!selected?<p className="sic-empty">{L.select}</p>:<>
     <div className="sic-detail-head"><div><span className={`sic-severity ${selected.severity.toLowerCase()}`}>{sevName(selected.severity)}</span><h2>{selected.title}</h2><small>{selected.id}</small></div><span className="sic-status">{statusName(selected.status)}</span></div>
     <div className="sic-fields"><label><span><UserRound size={14}/>{L.assigned}</span><input value={assigned} onChange={e=>setAssigned(e.target.value)} placeholder={fa?'نام یا شناسه مسئول':'Assignee name or ID'}/></label><label><span><CalendarClock size={14}/>{L.due}</span><input type="datetime-local" value={due} onChange={e=>setDue(e.target.value)}/></label></div>
     <div className="sic-sla"><span>{L.response}: {selected.firstResponseAtUtc?new Date(selected.firstResponseAtUtc).toLocaleString(fa?'fa-IR':'en-GB'):'—'}</span><b className={selected.dueAtUtc&&new Date(selected.dueAtUtc)<new Date()&&selected.status!=='Resolved'?'late':''}>{selected.dueAtUtc?(new Date(selected.dueAtUtc)<new Date()&&selected.status!=='Resolved'?L.overdue:L.onTrack):'SLA —'}</b></div>
     <label className="sic-resolution"><span>{L.resolution}</span><textarea rows={2} value={note} onChange={e=>setNote(e.target.value)}/></label>
     <button className="sic-primary" onClick={()=>void save()} disabled={saving}>{saving?L.loading:L.save}</button>
     <div className="sic-activity"><div className="sic-panel-title"><h3>{L.activities}</h3><MessageSquare size={17}/></div>
      <div className="sic-add-activity"><div className="sic-activity-controls"><select value={activityType} onChange={e=>setActivityType(e.target.value)}><option value="Comment">{L.comment}</option><option value="Evidence">{L.evidence}</option><option value="Decision">{L.decision}</option></select><textarea rows={2} value={content} onChange={e=>setContent(e.target.value)} placeholder={L.placeholder}/></div><button onClick={()=>void addActivity()} disabled={saving||!content.trim()}><FilePlus2 size={15}/>{L.add}</button></div>
      {activities.map(a=><div className="sic-activity-item" key={a.id}><div><b>{a.activityType==='Evidence'?L.evidence:a.activityType==='Decision'?L.decision:L.comment}</b><small>{new Date(a.createdAtUtc).toLocaleString(fa?'fa-IR':'en-GB')}</small></div><p>{a.content}</p></div>)}
      {!activities.length&&<p className="sic-empty">{fa?'هنوز فعالیتی ثبت نشده است.':'No activity recorded yet.'}</p>}
     </div>
    </>}
   </article>
  </div>
  <p className="sic-note"><CheckCircle2 size={14}/>{fa?'این مرکز سوابق رسیدگی و SLA را ثبت می‌کند؛ ثبت شاهد به‌معنای اعتبارسنجی یا نگهداری فایل پیوست نیست.':'This center records case activity and SLA metadata. Evidence entries are text records, not validated file attachments.'}</p>
 </section>;
}
