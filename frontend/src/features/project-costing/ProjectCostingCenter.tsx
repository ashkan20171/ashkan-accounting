import { useEffect, useMemo, useState } from 'react';
import { BriefcaseBusiness, Building2, RefreshCw, TrendingUp } from 'lucide-react';

type Language = 'fa' | 'en';
type Project = { id:string; code:string; name:string; customerName?:string; contractValue:number; currencyCode:string; status:number; revenue:number; expense:number; profit:number; marginPercent:number };
type Center = { id:string; code:string; name:string; department?:string; debit:number; credit:number; netActivity:number };
const money = (n:number, fa:boolean) => new Intl.NumberFormat(fa?'fa-IR':'en-US',{maximumFractionDigits:0}).format(n);
export default function ProjectCostingCenter({language}:{language:Language}) {
  const fa=language==='fa';
  const [tab,setTab]=useState<'projects'|'centers'>('projects');
  const [projects,setProjects]=useState<Project[]>([]);
  const [centers,setCenters]=useState<Center[]>([]);
  const [loading,setLoading]=useState(false);
  const [error,setError]=useState('');
  const [projectCode,setProjectCode]=useState('');
  const [projectName,setProjectName]=useState('');
  const [centerCode,setCenterCode]=useState('');
  const [centerName,setCenterName]=useState('');
  const companyId=sessionStorage.getItem('ashkan.activeCompanyId')||JSON.parse(sessionStorage.getItem('ashkan.companies')||'[]')[0]?.id;
  const token=sessionStorage.getItem('ashkan.accessToken');
  const api=`/api/companies/${companyId}/project-costing`;
  async function load(){
    if(!companyId||!token){setError(fa?'شرکت فعال یا نشست ورود پیدا نشد.':'No active company or authenticated session.');return;}
    setLoading(true);setError('');
    try{
      const headers={Authorization:`Bearer ${token}`};
      const [p,c]=await Promise.all([fetch(`${api}/project-performance`,{headers}),fetch(`${api}/cost-center-performance`,{headers})]);
      if(!p.ok||!c.ok) throw new Error(`HTTP ${!p.ok?p.status:c.status}`);
      const pj=await p.json(), cc=await c.json();setProjects(pj.rows||[]);setCenters(cc.rows||[]);
    }catch(e){setError(fa?'دریافت اطلاعات ناموفق بود؛ اتصال API را بررسی کنید.':`Unable to load data: ${String(e)}`);}
    finally{setLoading(false);}
  }
  useEffect(()=>{void load();},[companyId]);
  async function createProject(){
    const today=new Date().toISOString().slice(0,10);
    await create(`${api}/projects`,{code:projectCode,name:projectName,startDate:today,contractValue:0,currencyCode:'IRR'});
    setProjectCode('');setProjectName('');await load();
  }
  async function createCenter(){
    await create(`${api}/cost-centers`,{code:centerCode,name:centerName});
    setCenterCode('');setCenterName('');await load();
  }
  async function create(url:string,body:unknown){
    try{const r=await fetch(url,{method:'POST',headers:{'Content-Type':'application/json',Authorization:`Bearer ${token}`},body:JSON.stringify(body)});
      if(!r.ok) throw new Error(`HTTP ${r.status}`);setError('');
    }catch(e){setError(fa?'ثبت اطلاعات انجام نشد.':'Save failed: '+String(e));}
  }
  const totals=useMemo(()=>({revenue:projects.reduce((a,x)=>a+x.revenue,0),expense:projects.reduce((a,x)=>a+x.expense,0),profit:projects.reduce((a,x)=>a+x.profit,0)}),[projects]);
  return <section className="workspace">
    <div className="page-heading"><div><div className="eyebrow"><span className="live-dot"/>{fa?'مدیریت عملکرد و ابعاد تحلیلی':'PROJECT PERFORMANCE & ANALYTICS'}</div><h1>{fa?'حسابداری پروژه و مراکز هزینه':'Project & Cost Accounting'}</h1><p>{fa?'سودآوری پروژه‌ها و کنترل هزینه واحدهای سازمانی':'Track project profitability and organizational cost-center activity.'}</p></div><button className="date-button" onClick={()=>void load()}><RefreshCw size={15}/>{fa?'بروزرسانی':'Refresh'}</button></div>
    {error&&<div className="empty-state">{error}</div>}
    <div className="metrics-grid">
      <article className="metric-card"><div className="metric-top"><span className="metric-icon blue"><TrendingUp size={20}/></span></div><p className="metric-label">{fa?'درآمد پروژه‌ها':'Project revenue'}</p><strong className="metric-value">{money(totals.revenue,fa)}</strong></article>
      <article className="metric-card"><div className="metric-top"><span className="metric-icon orange"><Building2 size={20}/></span></div><p className="metric-label">{fa?'هزینه پروژه‌ها':'Project expenses'}</p><strong className="metric-value">{money(totals.expense,fa)}</strong></article>
      <article className="metric-card"><div className="metric-top"><span className="metric-icon green"><BriefcaseBusiness size={20}/></span></div><p className="metric-label">{fa?'سود عملیاتی پروژه‌ها':'Project operating profit'}</p><strong className="metric-value">{money(totals.profit,fa)}</strong></article>
    </div>
    <div className="panel transactions-panel">
      <div className="panel-heading table-heading"><div><h2>{fa?'مدیریت پروژه و مراکز هزینه':'Projects & cost centers'}</h2><p>{fa?'ابعاد تحلیلی به ردیف‌های سند حسابداری متصل می‌شوند.':'Dimensions are assigned at journal-line level.'}</p></div>
      <div className="heading-actions"><button className={tab==='projects'?'primary-button':'date-button'} onClick={()=>setTab('projects')}>{fa?'پروژه‌ها':'Projects'}</button><button className={tab==='centers'?'primary-button':'date-button'} onClick={()=>setTab('centers')}>{fa?'مراکز هزینه':'Cost centers'}</button></div></div>
      {tab==='projects'?<><div className="heading-actions" style={{padding:'16px',flexWrap:'wrap'}}><input className="date-button" placeholder={fa?'کد پروژه':'Project code'} value={projectCode} onChange={e=>setProjectCode(e.target.value)}/><input className="date-button" placeholder={fa?'نام پروژه':'Project name'} value={projectName} onChange={e=>setProjectName(e.target.value)}/><button className="primary-button" disabled={!projectCode||!projectName} onClick={()=>void createProject()}>{fa?'افزودن پروژه':'Add project'}</button></div>
      <div className="table-wrap"><table><thead><tr>{[fa?'کد':'Code',fa?'پروژه':'Project',fa?'درآمد':'Revenue',fa?'هزینه':'Expense',fa?'سود':'Profit',fa?'حاشیه سود':'Margin'].map(x=><th key={x}>{x}</th>)}</tr></thead><tbody>{projects.map(p=><tr key={p.id}><td>{p.code}</td><td>{p.name}</td><td>{money(p.revenue,fa)}</td><td>{money(p.expense,fa)}</td><td>{money(p.profit,fa)}</td><td>{p.marginPercent}%</td></tr>)}</tbody></table>{!projects.length&&!loading&&<div className="empty-state">{fa?'پروژه‌ای ثبت نشده است.':'No projects yet.'}</div>}</div></>:
      <><div className="heading-actions" style={{padding:'16px',flexWrap:'wrap'}}><input className="date-button" placeholder={fa?'کد مرکز هزینه':'Cost center code'} value={centerCode} onChange={e=>setCenterCode(e.target.value)}/><input className="date-button" placeholder={fa?'نام مرکز هزینه':'Cost center name'} value={centerName} onChange={e=>setCenterName(e.target.value)}/><button className="primary-button" disabled={!centerCode||!centerName} onClick={()=>void createCenter()}>{fa?'افزودن مرکز':'Add center'}</button></div>
      <div className="table-wrap"><table><thead><tr>{[fa?'کد':'Code',fa?'مرکز هزینه':'Cost center',fa?'بدهکار':'Debit',fa?'بستانکار':'Credit',fa?'خالص گردش':'Net activity'].map(x=><th key={x}>{x}</th>)}</tr></thead><tbody>{centers.map(c=><tr key={c.id}><td>{c.code}</td><td>{c.name}</td><td>{money(c.debit,fa)}</td><td>{money(c.credit,fa)}</td><td>{money(c.netActivity,fa)}</td></tr>)}</tbody></table>{!centers.length&&!loading&&<div className="empty-state">{fa?'مرکز هزینه‌ای ثبت نشده است.':'No cost centers yet.'}</div>}</div></>}
      {loading&&<div className="empty-state">{fa?'در حال دریافت اطلاعات...':'Loading...'}</div>}
    </div>
    <p className="demo-note">{fa?'برای تحلیل دقیق، پروژه و مرکز هزینه را در ردیف‌های اسناد حسابداری ثبت کنید.':'Assign project and cost center dimensions to journal-entry lines for meaningful reports.'}</p>
  </section>;
}
