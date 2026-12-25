import AuthScreen from './features/auth/AuthScreen';
import ReportsCenter from './features/reports/ReportsCenter';
import CommerceCenter from './features/commerce/CommerceCenter';
import InventoryCenter from './features/inventory/InventoryCenter';
import PayrollCenter from './features/payroll/PayrollCenter';
import FixedAssetsCenter from './features/fixed-assets/FixedAssetsCenter';
import BudgetCenter from './features/budgets/BudgetCenter';
import ProjectCostingCenter from './features/project-costing/ProjectCostingCenter';
import CashFlowCenter from './features/cash-flow/CashFlowCenter';
import ApprovalCenter from './features/approvals/ApprovalCenter';
import EmailAnalyticsCenter from './features/email-analytics/EmailAnalyticsCenter';
import EmailReputationCenter from './features/email-reputation/EmailReputationCenter';
import EmailConsentCenter from './features/email-consent/EmailConsentCenter';
import PrivacyRequestsCenter from './features/privacy-requests/PrivacyRequestsCenter';
import DataRetentionCenter from './features/data-retention/DataRetentionCenter';
import PrivacyCenterDashboard from './features/privacy-center/PrivacyCenterDashboard';
import PrivacySecurityCenter from './features/privacy-security/PrivacySecurityCenter';
import SecurityMonitoringCenter from './features/security-monitoring/SecurityMonitoringCenter';
import BankReconciliationCenter from './features/bank-reconciliation/BankReconciliationCenter';
import { useMemo, useState } from 'react';
import { Area, AreaChart, CartesianGrid, Cell, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import {
  Activity,
  AlertTriangle,
  ArrowDownLeft,
  ArrowUpLeft,
  Bell,
  BookOpen,
  Boxes,
  BriefcaseBusiness,
  CalendarDays,
  ChevronDown,
  CircleHelp,
  FileBarChart,
  FileText,
  Globe2,
  LayoutDashboard,
  LogOut,
  Mail,
  ClipboardCheck,
  ShieldCheck,
  Menu,
  Moon,
  Plus,
  Search,
  Settings,
  Sun,
  Users,
  Wallet,
  X
} from 'lucide-react';
import { expenseMix, monthlyFlow, transactions } from './data/dashboard';
import IdentitySecurityCenter from './features/identity-security/IdentitySecurityCenter';
import LoginIntelligenceCenter from './features/login-intelligence/LoginIntelligenceCenter';
import AccessGovernanceCenter from './features/access-governance/AccessGovernanceCenter';
import SecurityOperationsCenter from './features/security-operations/SecurityOperationsCenter';
import SecurityIntelligenceCenter from './features/security-intelligence/SecurityIntelligenceCenter';
import SecurityIncidentCenter from './features/security-incident-center/SecurityIncidentCenter';

type Language = 'fa' | 'en';
type NavItem = { label: string; icon: typeof LayoutDashboard; section?: string };
const faNav: NavItem[] = [
  { label: 'داشبورد', icon: LayoutDashboard, section: 'نمای کلی' }, { label: 'گردش کار و تأییدها', icon: ShieldCheck, section: 'کنترل و تأیید' }, { label: 'اسناد حسابداری', icon: FileText },
  { label: 'کدینگ حساب‌ها', icon: BookOpen }, { label: 'دفاتر و ترازها', icon: FileBarChart },
  { label: 'دریافت و پرداخت', icon: Wallet, section: 'عملیات مالی' }, { label: 'تطبیق بانکی', icon: BriefcaseBusiness }, { label: 'پیش‌بینی نقدینگی', icon: Activity }, { label: 'حساب‌های بانکی', icon: BriefcaseBusiness },
  { label: 'اشخاص و طرف حساب‌ها', icon: Users }, { label: 'فاکتورها', icon: FileText }, { label: 'کالا و انبار', icon: Boxes },
  { label: 'حسابداری پروژه', icon: BriefcaseBusiness, section: 'مدیریت' }, { label: 'گزارش‌های مالی', icon: Activity }, { label: 'تحلیل ایمیل', icon: Mail }, { label: 'اعتبار ایمیل', icon: ShieldCheck }, { label: 'رضایت ایمیل', icon: ClipboardCheck }, { label: 'درخواست‌های حریم خصوصی', icon: ClipboardCheck }, { label: 'نگهداری داده', icon: ClipboardCheck }, { label: 'مرکز حریم خصوصی', icon: ShieldCheck }, { label: 'امنیت حریم خصوصی', icon: ShieldCheck }, { label: 'پایش امنیت', icon: Activity }, { label: 'مرکز عملیات امنیتی', icon: ShieldCheck }, { label: 'هوشمندی امنیتی', icon: ShieldCheck }, { label: 'مدیریت حوادث امنیتی', icon: AlertTriangle }, { label: 'امنیت هویت', icon: ShieldCheck }, { label: 'هوشمندی ورود', icon: Activity }, { label: 'حاکمیت دسترسی', icon: ShieldCheck }, { label: 'کاربران و دسترسی', icon: ShieldCheck }, { label: 'تنظیمات', icon: Settings },
];
const enNav: NavItem[] = [
  { label: 'Dashboard', icon: LayoutDashboard, section: 'OVERVIEW' }, { label: 'Workflow & Approvals', icon: ShieldCheck, section: 'CONTROL' }, { label: 'Journal Entries', icon: FileText }, { label: 'Chart of Accounts', icon: BookOpen },
  { label: 'Ledgers & Balances', icon: FileBarChart }, { label: 'Receipts & Payments', icon: Wallet, section: 'FINANCE' }, { label: 'Bank Reconciliation', icon: BriefcaseBusiness }, { label: 'Cash Flow Forecast', icon: Activity }, { label: 'Bank Accounts', icon: BriefcaseBusiness },
  { label: 'Contacts', icon: Users }, { label: 'Invoices', icon: FileText }, { label: 'Inventory', icon: Boxes }, { label: 'Budgeting', icon: Wallet, section: 'MANAGEMENT' }, { label: 'Fixed Assets', icon: Wallet, section: 'MANAGEMENT' }, { label: 'Payroll & HR', icon: Wallet, section: 'MANAGEMENT' }, { label: 'Project Costing', icon: BriefcaseBusiness, section: 'MANAGEMENT' }, { label: 'Financial Reports', icon: Activity }, { label: 'Email Analytics', icon: Mail }, { label: 'Email Reputation', icon: ShieldCheck }, { label: 'Email Consent', icon: ClipboardCheck }, { label: 'Privacy Requests', icon: ClipboardCheck }, { label: 'Data Retention', icon: ClipboardCheck }, { label: 'Privacy Center', icon: ShieldCheck }, { label: 'Privacy Security', icon: ShieldCheck }, { label: 'Security Monitoring', icon: Activity }, { label: 'Security Operations', icon: ShieldCheck }, { label: 'Security Intelligence', icon: ShieldCheck }, { label: 'Incident Management', icon: AlertTriangle }, { label: 'Identity Security', icon: ShieldCheck }, { label: 'Login Intelligence', icon: Activity }, { label: 'Access Governance', icon: ShieldCheck },
  { label: 'Users & Roles', icon: ShieldCheck }, { label: 'Settings', icon: Settings },
];
const copy = {
  fa: { title: 'داشبورد مدیریتی', welcome: 'خوش آمدید، مدیر عزیز', subtitle: 'در اینجا نمایی از وضعیت مالی کسب‌وکار شما را مشاهده می‌کنید.', search: 'جستجو در سیستم...', today: 'امروز', income: 'مجموع درآمد', expense: 'مجموع هزینه‌ها', profit: 'سود خالص', cash: 'موجودی نقد و بانک', trend: 'نسبت به ماه گذشته', flow: 'روند درآمد و هزینه', mix: 'ترکیب هزینه‌ها', recent: 'آخرین تراکنش‌ها', all: 'مشاهده همه', transaction: 'شرح تراکنش', date: 'تاریخ', type: 'نوع', amount: 'مبلغ (ریال)', status: 'وضعیت', add: 'ثبت سند جدید', receive: 'دریافت', pay: 'پرداخت', approved: 'تأیید شده', pending: 'در انتظار', demo: 'اطلاعات نمایشی', month: '۱۲ ماه اخیر' },
  en: { title: 'Management dashboard', welcome: 'Welcome back, Admin', subtitle: 'Here is an overview of your business financial performance.', search: 'Search anything...', today: 'Today', income: 'Total income', expense: 'Total expenses', profit: 'Net profit', cash: 'Cash & bank balance', trend: 'vs. last month', flow: 'Income & expense trend', mix: 'Expense breakdown', recent: 'Recent transactions', all: 'View all', transaction: 'Transaction', date: 'Date', type: 'Type', amount: 'Amount (IRR)', status: 'Status', add: 'New journal entry', receive: 'Income', pay: 'Expense', approved: 'Approved', pending: 'Pending', demo: 'Demo data', month: 'Last 12 months' },
};
function MetricCard({ title, value, change, icon: Icon, tone }: { title: string; value: string; change: string; icon: typeof Wallet; tone: string }) {
  return <article className="metric-card"><div className="metric-top"><span className={`metric-icon ${tone}`}><Icon size={20}/></span><span className="metric-change"><ArrowUpLeft size={13}/>{change}</span></div><p className="metric-label">{title}</p><strong className="metric-value">{value}</strong><span className="metric-foot">در مقایسه با ماه قبل</span></article>;
}
export default function App() {
  const [authenticated, setAuthenticated] = useState(() => Boolean(sessionStorage.getItem('ashkan.accessToken')));
  const [language, setLanguage] = useState<Language>('fa');
  const [dark, setDark] = useState(false);
  const [mobileOpen, setMobileOpen] = useState(false);
  const [active, setActive] = useState('داشبورد');
  const [query, setQuery] = useState('');
  const t = copy[language]; const rtl = language === 'fa';
  const nav = rtl ? faNav : enNav;
  const rows = useMemo(() => transactions.filter((item) => `${item.title} ${item.id}`.toLowerCase().includes(query.toLowerCase())), [query]);
  const money = rtl ? '۱,۲۸۴,۵۰۰,۰۰۰' : '1,284,500,000';
  if (!authenticated) return <AuthScreen onAuthenticated={() => setAuthenticated(true)} />;
  const currentUser = JSON.parse(sessionStorage.getItem('ashkan.user') ?? '{"displayName":"User","email":""}');
  const userCompanies = JSON.parse(sessionStorage.getItem('ashkan.companies') ?? '[]') as { id: string; name: string }[];
  const activeCompany = userCompanies.find((item) => item.id === sessionStorage.getItem('ashkan.activeCompanyId')) ?? userCompanies[0];
  return <div className={`app-shell ${dark ? 'dark' : ''}`} dir={rtl ? 'rtl' : 'ltr'}>
    {mobileOpen && <button className="mobile-scrim" aria-label="Close menu" onClick={() => setMobileOpen(false)} />}
    <aside className={`sidebar ${mobileOpen ? 'sidebar-open' : ''}`}>
      <div className="brand"><div className="brand-mark">A</div><div><b>Ashkan</b><span>ACCOUNTING</span></div><button className="close-menu" onClick={() => setMobileOpen(false)} aria-label="Close"><X size={18}/></button></div>
      <div className="company-switch"><div className="company-avatar">آ</div><div className="company-name"><b>{activeCompany?.name ?? (rtl ? 'شرکت انتخاب نشده' : 'No company selected')}</b><span>{rtl ? 'سال مالی ۱۴۰۵' : 'Fiscal year 2026'}</span></div><ChevronDown size={15}/></div>
      <nav className="nav-list">{nav.map((item) => <div key={item.label}>{item.section && <p className="nav-section">{item.section}</p>}<button className={`nav-item ${active === item.label ? 'active' : ''}`} onClick={() => { setActive(item.label); setMobileOpen(false); }}><item.icon size={18}/><span>{item.label}</span>{item.label === (rtl ? 'اسناد حسابداری' : 'Journal Entries') && <i className="nav-count">۸</i>}</button></div>)}</nav>
      <div className="sidebar-bottom"><div className="help-card"><div className="help-icon"><CircleHelp size={18}/></div><b>{rtl ? 'به راهنمایی نیاز دارید؟' : 'Need a hand?'}</b><p>{rtl ? 'راهنمای استفاده از اشکان را ببینید.' : 'Explore the Ashkan user guide.'}</p><button>{rtl ? 'مشاهده راهنما' : 'Open help center'} <ArrowUpLeft size={13}/></button></div><div className="profile"><div className="profile-avatar">{currentUser.displayName?.slice(0,1) ?? 'A'}</div><div className="profile-name"><b>{currentUser.displayName}</b><span>{currentUser.email}</span></div><button aria-label="Sign out" onClick={() => { sessionStorage.clear(); setAuthenticated(false); }}><LogOut size={17}/></button></div></div>
    </aside>
    <main className="main-area">
      <header className="topbar"><div className="topbar-start"><button className="icon-button menu-button" onClick={() => setMobileOpen(true)} aria-label="Open menu"><Menu size={20}/></button><div className="breadcrumb">{rtl ? 'خانه' : 'Home'} <span>/</span> <b>{active}</b></div></div><div className="topbar-actions"><label className="search-box"><Search size={17}/><input value={query} onChange={(e) => setQuery(e.target.value)} placeholder={t.search}/><kbd>⌘ K</kbd></label><button className="icon-button" onClick={() => setDark(!dark)} aria-label="Toggle theme">{dark ? <Sun size={18}/> : <Moon size={18}/>}</button><button className="icon-button language-button" onClick={() => setLanguage(rtl ? 'en' : 'fa')} aria-label="Change language"><Globe2 size={18}/><span>{rtl ? 'EN' : 'فا'}</span></button><button className="icon-button notification" aria-label="Notifications"><Bell size={18}/><i/></button><div className="top-avatar">م</div></div></header>
      <div className="page-content">{active === (rtl ? 'تطبیق بانکی' : 'Bank Reconciliation') ? <BankReconciliationCenter language={language}/> : active === (rtl ? 'گردش کار و تأییدها' : 'Workflow & Approvals') ? <ApprovalCenter language={language}/> : active === (rtl ? 'پیش‌بینی نقدینگی' : 'Cash Flow Forecast') ? <CashFlowCenter language={language}/> : active === (rtl ? 'حسابداری پروژه' : 'Project Costing') ? <ProjectCostingCenter language={language}/> : active === (rtl ? 'بودجه‌بندی' : 'Budgeting') ? <BudgetCenter language={language}/> : active === (rtl ? 'دارایی‌های ثابت' : 'Fixed Assets') ? <FixedAssetsCenter language={language}/> : active === (rtl ? 'حقوق و دستمزد' : 'Payroll & HR') ? <PayrollCenter language={language}/> : active === (rtl ? 'گزارش‌های مالی' : 'Financial Reports') ? <ReportsCenter language={language}/> : active === (rtl ? 'تحلیل ایمیل' : 'Email Analytics') ? <EmailAnalyticsCenter language={language}/> : active === (rtl ? 'اعتبار ایمیل' : 'Email Reputation') ? <EmailReputationCenter language={language}/> : active === (rtl ? 'رضایت ایمیل' : 'Email Consent') ? <EmailConsentCenter language={language}/> : active === (rtl ? 'درخواست‌های حریم خصوصی' : 'Privacy Requests') ? <PrivacyRequestsCenter language={language}/> : active === (rtl ? 'نگهداری داده' : 'Data Retention') ? <DataRetentionCenter language={language}/> : active === (rtl ? 'مرکز حریم خصوصی' : 'Privacy Center') ? <PrivacyCenterDashboard language={language}/> : active === (rtl ? 'امنیت حریم خصوصی' : 'Privacy Security') ? <PrivacySecurityCenter language={language}/> : active === (rtl ? 'پایش امنیت' : 'Security Monitoring') ? <SecurityMonitoringCenter language={language}/> : active === (rtl ? 'مرکز عملیات امنیتی' : 'Security Operations') ? <SecurityOperationsCenter language={language}/> : active === (rtl ? 'هوشمندی امنیتی' : 'Security Intelligence') ? <SecurityIntelligenceCenter language={language}/> : active === (rtl ? 'مدیریت حوادث امنیتی' : 'Incident Management') ? <SecurityIncidentCenter language={language}/> : active === (rtl ? 'امنیت هویت' : 'Identity Security') ? <IdentitySecurityCenter language={language}/> : active === (rtl ? 'هوشمندی ورود' : 'Login Intelligence') ? <LoginIntelligenceCenter language={language}/> : active === (rtl ? 'حاکمیت دسترسی' : 'Access Governance') ? <AccessGovernanceCenter language={language}/> : active === (rtl ? 'فاکتورها' : 'Invoices') || active === (rtl ? 'اشخاص و طرف حساب‌ها' : 'Contacts') ? <CommerceCenter language={language}/> : active === (rtl ? 'کالا و انبار' : 'Inventory') ? <InventoryCenter language={language}/> : <><div className="page-heading"><div><div className="eyebrow"><span className="live-dot"/>{rtl ? 'نمای کلی کسب‌وکار' : 'BUSINESS OVERVIEW'}</div><h1>{t.title}</h1><p>{t.subtitle}</p></div><div className="heading-actions"><button className="date-button"><CalendarDays size={16}/>{t.today}<ChevronDown size={14}/></button><button className="primary-button"><Plus size={17}/>{t.add}</button></div></div>
        <div className="welcome-strip"><div className="welcome-symbol"><Activity size={21}/></div><div><b>{t.welcome}</b><span>{rtl ? 'عملکرد مالی مجموعه در یک نگاه؛ تصمیم‌های بهتر با اطلاعات دقیق‌تر.' : 'Your financial performance at a glance. Better data, smarter decisions.'}</span></div><span className="welcome-date">{rtl ? 'دوشنبه، ۲۳ آذر ۱۴۰۵' : 'Monday, December 14, 2026'}</span></div>
        <section className="metrics-grid"><MetricCard title={t.income} value="۲,۴۸۰,۰۰۰,۰۰۰" change="۱۲.۸٪" icon={ArrowDownLeft} tone="blue"/><MetricCard title={t.expense} value="۱,۱۹۵,۵۰۰,۰۰۰" change="۸.۲٪" icon={ArrowUpLeft} tone="orange"/><MetricCard title={t.profit} value="۱,۲۸۴,۵۰۰,۰۰۰" change="۱۸.۴٪" icon={Activity} tone="green"/><MetricCard title={t.cash} value={money} change="۵.۶٪" icon={Wallet} tone="purple"/></section>
        <section className="charts-grid"><article className="panel flow-panel"><div className="panel-heading"><div><h2>{t.flow}</h2><p>{rtl ? 'مبالغ به میلیون ریال' : 'Amounts in million IRR'}</p></div><button className="select-button">{t.month}<ChevronDown size={14}/></button></div><div className="legend"><span><i className="legend-income"/>{t.income}</span><span><i className="legend-expense"/>{t.expense}</span></div><div className="chart-area"><ResponsiveContainer width="100%" height="100%"><AreaChart data={monthlyFlow} margin={{ top: 10, right: 4, left: -12, bottom: 0 }}><defs><linearGradient id="incomeFill" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="#3569c8" stopOpacity={0.2}/><stop offset="95%" stopColor="#3569c8" stopOpacity={0}/></linearGradient><linearGradient id="expenseFill" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="#22a69a" stopOpacity={0.16}/><stop offset="95%" stopColor="#22a69a" stopOpacity={0}/></linearGradient></defs><CartesianGrid strokeDasharray="3 4" vertical={false} stroke="var(--grid)"/><XAxis dataKey="month" tick={{ fontSize: 10, fill: 'var(--muted)' }} axisLine={false} tickLine={false} interval={1}/><YAxis tick={{ fontSize: 10, fill: 'var(--muted)' }} axisLine={false} tickLine={false}/><Tooltip contentStyle={{ background: 'var(--panel)', border: '1px solid var(--border)', borderRadius: 12, color: 'var(--text)', fontFamily: 'inherit', fontSize: 12 }}/><Area type="monotone" dataKey="income" name={t.income} stroke="#3569c8" strokeWidth={2.5} fill="url(#incomeFill)"/><Area type="monotone" dataKey="expense" name={t.expense} stroke="#22a69a" strokeWidth={2.5} fill="url(#expenseFill)"/></AreaChart></ResponsiveContainer></div></article>
          <article className="panel mix-panel"><div className="panel-heading"><div><h2>{t.mix}</h2><p>{rtl ? 'سهم هر گروه از کل هزینه‌ها' : 'Share of total expenses'}</p></div><button className="more-button">•••</button></div><div className="donut-wrap"><ResponsiveContainer width="100%" height="100%"><PieChart><Pie data={expenseMix} dataKey="value" nameKey="name" innerRadius="66%" outerRadius="88%" paddingAngle={3} stroke="none">{expenseMix.map((entry) => <Cell key={entry.name} fill={entry.color}/>)}</Pie><Tooltip formatter={(value) => `${value}%`} contentStyle={{ background: 'var(--panel)', border: '1px solid var(--border)', borderRadius: 10, fontFamily: 'inherit' }}/></PieChart></ResponsiveContainer><div className="donut-center"><b>۱۰۰٪</b><span>{rtl ? 'کل هزینه‌ها' : 'Total'}</span></div></div><div className="mix-legend">{expenseMix.map((item) => <div key={item.name}><span><i style={{ background: item.color }}/>{rtl ? item.name : ({'حقوق و دستمزد':'Payroll','خرید کالا':'Purchases','اجاره و خدمات':'Rent & services','سایر هزینه‌ها':'Other expenses'} as Record<string,string>)[item.name]}</span><b>{item.value}%</b></div>)}</div></article></section>
        <section className="panel transactions-panel"><div className="panel-heading table-heading"><div><h2>{t.recent}</h2><p>{rtl ? 'آخرین رویدادهای ثبت‌شده در سیستم' : 'Latest activity recorded in your workspace'}</p></div><button className="text-button">{t.all}<ArrowUpLeft size={14}/></button></div><div className="table-wrap"><table><thead><tr><th>{t.transaction}</th><th>{rtl ? 'شماره سند' : 'Reference'}</th><th>{t.date}</th><th>{t.type}</th><th>{t.amount}</th><th>{t.status}</th></tr></thead><tbody>{rows.map((row) => <tr key={row.id}><td className="transaction-title"><span className={`transaction-icon ${row.type === 'دریافت' ? 'receive' : 'pay'}`}>{row.type === 'دریافت' ? <ArrowDownLeft size={15}/> : <ArrowUpLeft size={15}/>}</span>{rtl ? row.title : ({'دریافت از شرکت پارس تجارت':'Receipt from Pars Trading','پرداخت هزینه خدمات':'Service expense payment','فروش محصولات':'Product sale','خرید مواد اولیه':'Raw material purchase'} as Record<string,string>)[row.title]}</td><td className="reference">{row.id}</td><td>{row.date}</td><td><span className={`type-pill ${row.type === 'دریافت' ? 'income-pill' : 'expense-pill'}`}>{rtl ? row.type : row.type === 'دریافت' ? 'Income' : 'Expense'}</span></td><td className="amount-cell">{row.amount}</td><td><span className={`status-pill ${row.status === 'تأیید شده' ? 'approved' : 'pending'}`}><i/>{rtl ? row.status : row.status === 'تأیید شده' ? 'Approved' : 'Pending'}</span></td></tr>)}</tbody></table>{rows.length === 0 && <div className="empty-state">{rtl ? 'تراکنشی با این عبارت پیدا نشد.' : 'No transactions match your search.'}</div>}</div><div className="table-footer"><span>{rtl ? 'نمایش ۴ تراکنش اخیر' : `Showing ${rows.length} recent transactions`}</span><span className="demo-note">● {t.demo}</span></div></section>
        <footer className="footer"><span>© 2026 Ashkan Accounting. {rtl ? 'تمامی حقوق محفوظ است.' : 'All rights reserved.'}</span><span>{rtl ? 'نسخه آزمایشی رابط کاربری · ۰.۳.۰' : 'UI preview · v0.3.0'}</span></footer></>}
      </div>
    </main>
  </div>;
}
