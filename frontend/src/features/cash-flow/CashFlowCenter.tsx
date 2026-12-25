import { useEffect, useMemo, useState } from 'react';
import { AlertTriangle, CalendarClock, RefreshCw, TrendingDown, TrendingUp, Wallet } from 'lucide-react';

type Language='fa'|'en';
type Forecast={asOf:string;endDate:string;horizonDays:number;scenario:number;currencies:Array<{currencyCode:string;openingBalance:number;totalInflows:number;totalOutflows:number;netCashFlow:number;closingBalance:number;minimumProjectedBalance:number;minimumBalanceDate:string;hasNegativeBalance:boolean;daily:Array<{date:string;inflow:number;outflow:number;closingBalance:number;isNegative:boolean}>}>};
const num=(n:number,fa:boolean)=>new Intl.NumberFormat(fa?'fa-IR':'en-US',{maximumFractionDigits:0}).format(n);
export default function CashFlowCenter({language}:{language:Language}){
 const fa=language==='fa';
 const [forecast,setForecast]=useState<Forecast|null>(null);
 const [scenario,setScenario]=useState('1');
 const [horizon,setHorizon]=useState('90');
 const [currency,setCurrency]=useState('IRR');
 const [opening,setOpening]=useState('0');
 const [openingDate,setOpeningDate]=useState(new Date().toISOString().slice(0,10));
 const [title,setTitle]=useState('');
 const [amount,setAmount]=useState('');
 const [expectedDate,setExpectedDate]=useState(new Date(Date.now()+7*86400000).toISOString().slice(0,10));
 const [direction,setDirection]=useState('1');
 const [probability,setProbability]=useState('100');
 const [itemCurrency,setItemCurrency]=useState('IRR');
 const [loading,setLoading]=useState(false);
 const [error,setError]=useState('');
 const [success,setSuccess]=useState('');
 const companyId=sessionStorage.getItem('ashkan.activeCompanyId')||JSON.parse(sessionStorage.getItem('ashkan.companies')||'[]')[0]?.id;
 const token=sessionStorage.getItem('ashkan.accessToken');
 const api=`/api/companies/${companyId}/cash-flow`;
 const headers={Authorization:`Bearer ${token}`,'Content-Type':'application/json'};
 async function load(){
  if(!companyId||!token){setError(fa?'شرکت فعال یا نشست ورود پیدا نشد.':'No active company or authenticated session.');return;}
  setLoading(true);setError('');
  try{const r=await fetch(`${api}/forecast?horizonDays=${horizon}&scenario=${scenario}&currencyCode=${currency}`,{headers});
   if(!r.ok)throw new Error(`HTTP ${r.status}`);setForecast(await r.json());}
  catch(e){setError(fa?'دریافت پیش‌بینی ناموفق بود. اتصال API را بررسی کنید.':`Forecast failed: ${String(e)}`);}
  finally{setLoading(false);}
 }
 useEffect(()=>{void load();},[companyId,scenario,horizon,currency]);
 async function saveOpening(){
  try{const r=await fetch(`${api}/opening-balances`,{method:'POST',headers,body:JSON.stringify({currencyCode:currency,asOfDate:openingDate,amount:Number(opening),source:'Opening cash position'})});
   if(!r.ok)throw new Error(`HTTP ${r.status}`);setSuccess(fa?'مانده اولیه ثبت شد.':'Opening balance saved.');await load();}
  catch(e){setError(fa?'ثبت مانده اولیه ناموفق بود.':String(e));}
 }
 async function addItem(){
  try{const r=await fetch(`${api}/items`,{method:'POST',headers,body:JSON.stringify({title,direction:Number(direction),expectedDate,amount:Number(amount),currencyCode:itemCurrency,probabilityPercent:Number(probability),scenario:1})});
   if(!r.ok)throw new Error(`HTTP ${r.status}`);setTitle('');setAmount('');setSuccess(fa?'جریان نقدی پیش‌بینی‌شده ثبت شد.':'Forecast item saved.');await load();}
  catch(e){setError(fa?'ثبت جریان نقدی ناموفق بود.':String(e));}
 }
 const totals=useMemo(()=>forecast?.currencies?.[0], [forecast]);
 return <section className="workspace">
  <div className="page-heading"><div><div className="eyebrow"><span className="live-dot"/>{fa?'برنامه‌ریزی و کنترل نقدینگی':'LIQUIDITY PLANNING & CONTROL'}</div><h1>{fa?'پیش‌بینی جریان نقدینگی':'Cash Flow Forecast'}</h1><p>{fa?'پیش‌بینی مانده نقد، ورودی‌ها، خروجی‌ها و ریسک کمبود وجه نقد':'Forecast cash position, expected inflows, outflows and liquidity risk.'}</p></div><button className="date-button" onClick={()=>void load()}><RefreshCw size={15}/>{fa?'بروزرسانی':'Refresh'}</button></div>
  {error&&<div className="empty-state">{error}</div>}{success&&<div className="demo-note">{success}</div>}
  <div className="panel" style={{padding:18,marginBottom:18}}>
   <div className="panel-heading"><div><h2>{fa?'تنظیمات پیش‌بینی':'Forecast settings'}</h2><p>{fa?'سناریو و افق زمانی موردنظر را انتخاب کنید.':'Choose scenario, forecast horizon and currency.'}</p></div></div>
   <div className="heading-actions" style={{flexWrap:'wrap'}}>
    <label>{fa?'سناریو':'Scenario'} <select className="date-button" value={scenario} onChange={e=>setScenario(e.target.value)}><option value="1">{fa?'پایه':'Base'}</option><option value="2">{fa?'خوش‌بینانه':'Optimistic'}</option><option value="3">{fa?'بدبینانه':'Pessimistic'}</option></select></label>
    <label>{fa?'افق پیش‌بینی':'Horizon'} <select className="date-button" value={horizon} onChange={e=>setHorizon(e.target.value)}><option value="30">30 {fa?'روز':'days'}</option><option value="60">60 {fa?'روز':'days'}</option><option value="90">90 {fa?'روز':'days'}</option><option value="180">180 {fa?'روز':'days'}</option><option value="365">365 {fa?'روز':'days'}</option></select></label>
    <label>{fa?'ارز':'Currency'} <input className="date-button" value={currency} maxLength={3} onChange={e=>setCurrency(e.target.value.toUpperCase())}/></label>
   </div>
  </div>
  {totals&&<><div className="metrics-grid">
   <article className="metric-card"><div className="metric-top"><span className="metric-icon purple"><Wallet size={20}/></span></div><p className="metric-label">{fa?'مانده اولیه':'Opening balance'}</p><strong className="metric-value">{num(totals.openingBalance,fa)} {totals.currencyCode}</strong></article>
   <article className="metric-card"><div className="metric-top"><span className="metric-icon blue"><TrendingUp size={20}/></span></div><p className="metric-label">{fa?'ورودی پیش‌بینی‌شده':'Forecast inflows'}</p><strong className="metric-value">{num(totals.totalInflows,fa)}</strong></article>
   <article className="metric-card"><div className="metric-top"><span className="metric-icon orange"><TrendingDown size={20}/></span></div><p className="metric-label">{fa?'خروجی پیش‌بینی‌شده':'Forecast outflows'}</p><strong className="metric-value">{num(totals.totalOutflows,fa)}</strong></article>
   <article className="metric-card"><div className="metric-top"><span className="metric-icon green"><CalendarClock size={20}/></span></div><p className="metric-label">{fa?'مانده پایان دوره':'Closing balance'}</p><strong className="metric-value">{num(totals.closingBalance,fa)}</strong></article>
  </div>
  {totals.hasNegativeBalance&&<div className="empty-state" style={{display:'flex',gap:10,alignItems:'center'}}><AlertTriangle color="#d97706"/>{fa?`هشدار: مانده پیش‌بینی‌شده در ${totals.minimumBalanceDate} منفی می‌شود.`:`Warning: projected cash becomes negative on ${totals.minimumBalanceDate}.`}</div>}
  <div className="panel transactions-panel"><div className="panel-heading table-heading"><div><h2>{fa?'برنامه روزانه نقدینگی':'Daily liquidity forecast'}</h2><p>{forecast?.asOf} — {forecast?.endDate}</p></div></div>
   <div className="table-wrap"><table><thead><tr>{[fa?'تاریخ':'Date',fa?'ورودی':'Inflows',fa?'خروجی':'Outflows',fa?'مانده پایان روز':'Closing balance',fa?'وضعیت':'Status'].map(x=><th key={x}>{x}</th>)}</tr></thead><tbody>{totals.daily.filter((_,i)=>i%Math.max(1,Math.floor(totals.daily.length/30))===0||i===totals.daily.length-1).map(d=><tr key={d.date}><td>{d.date}</td><td>{num(d.inflow,fa)}</td><td>{num(d.outflow,fa)}</td><td>{num(d.closingBalance,fa)}</td><td>{d.isNegative?<span className="type-pill expense-pill">{fa?'کسری نقدینگی':'Shortfall'}</span>:<span className="type-pill income-pill">{fa?'متعادل':'Positive'}</span>}</td></tr>)}</tbody></table></div>
  </div></>}
  <div className="grid-two" style={{display:'grid',gridTemplateColumns:'repeat(auto-fit,minmax(280px,1fr))',gap:18,marginTop:18}}>
   <div className="panel" style={{padding:18}}><h2>{fa?'ثبت مانده اولیه نقد و بانک':'Set opening cash position'}</h2><p>{fa?'مانده واقعی صندوق و بانک را در تاریخ مبنا وارد کنید.':'Enter reconciled cash and bank balance as of a date.'}</p><div className="form-grid" style={{display:'grid',gap:10}}><label>{fa?'تاریخ مبنا':'As-of date'}<input className="date-button" type="date" value={openingDate} onChange={e=>setOpeningDate(e.target.value)}/></label><label>{fa?'مبلغ مانده':'Opening amount'}<input className="date-button" type="number" value={opening} onChange={e=>setOpening(e.target.value)}/></label><button className="primary-button" onClick={()=>void saveOpening()}>{fa?'ذخیره مانده':'Save opening balance'}</button></div></div>
   <div className="panel" style={{padding:18}}><h2>{fa?'ثبت جریان نقدی برنامه‌ریزی‌شده':'Add planned cash flow'}</h2><p>{fa?'تعهدات، قراردادها یا دریافت‌ها و پرداخت‌های آتی را ثبت کنید.':'Add planned receipts, payments, contracts or commitments.'}</p><div style={{display:'grid',gap:10}}><input className="date-button" placeholder={fa?'عنوان':'Title'} value={title} onChange={e=>setTitle(e.target.value)}/><div className="heading-actions"><select className="date-button" value={direction} onChange={e=>setDirection(e.target.value)}><option value="1">{fa?'ورودی':'Inflow'}</option><option value="2">{fa?'خروجی':'Outflow'}</option></select><input className="date-button" type="date" value={expectedDate} onChange={e=>setExpectedDate(e.target.value)}/></div><div className="heading-actions"><input className="date-button" type="number" placeholder={fa?'مبلغ':'Amount'} value={amount} onChange={e=>setAmount(e.target.value)}/><input className="date-button" maxLength={3} value={itemCurrency} onChange={e=>setItemCurrency(e.target.value.toUpperCase())}/></div><label>{fa?'احتمال تحقق (%)':'Probability (%)'}<input className="date-button" type="number" min="0" max="100" value={probability} onChange={e=>setProbability(e.target.value)}/></label><button className="primary-button" disabled={!title||!amount||Number(amount)<=0} onClick={()=>void addItem()}>{fa?'ثبت جریان':'Add cash flow'}</button></div></div>
  </div>
  <p className="demo-note">{fa?'این پیش‌بینی تخمینی است و جایگزین تطبیق بانکی یا پیش‌بینی نقدینگی تأییدشده نیست.':'Forecasts are estimates, not a bank reconciliation or a certified treasury forecast.'}</p>
  {loading&&<div className="empty-state">{fa?'در حال محاسبه...':'Calculating...'}</div>}
 </section>;
}
