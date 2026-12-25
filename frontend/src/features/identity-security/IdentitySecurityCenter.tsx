import { useEffect, useState } from 'react';
import { KeyRound, Laptop, RefreshCw, ShieldCheck, Trash2 } from 'lucide-react';
import './identity-security.css';

type Props = { language: 'fa' | 'en' };
type Session = { id: string; companyId?: string; createdAtUtc: string; lastUsedAtUtc?: string; expiresAtUtc: string; ipAddress?: string; deviceName?: string; userAgent?: string };
const API = import.meta.env.VITE_API_URL ?? 'https://localhost:7001';

export default function IdentitySecurityCenter({ language }: Props) {
  const fa = language === 'fa';
  const [sessions, setSessions] = useState<Session[]>([]);
  const [code, setCode] = useState('');
  const [secret, setSecret] = useState('');
  const [uri, setUri] = useState('');
  const [mfaEnabled, setMfaEnabled] = useState(false);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState('');
  const token = sessionStorage.getItem('ashkan.accessToken') ?? '';
  const headers = { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' };

  async function load() {
    setBusy(true); setMessage('');
    try {
      const r = await fetch(`${API}/api/account/sessions`, { headers });
      if (!r.ok) throw new Error();
      setSessions(await r.json());
    } catch { setMessage(fa ? 'دریافت نشست‌ها انجام نشد.' : 'Could not load sessions.'); }
    finally { setBusy(false); }
  }
  useEffect(() => {
    void load();
    void fetch(`${API}/api/auth/mfa/status`, { headers }).then(r => r.ok ? r.json() : null).then(d => { if (d) setMfaEnabled(Boolean(d.enabled)); });
  }, []);

  async function setup() {
    setMessage('');
    try {
      const r = await fetch(`${API}/api/auth/mfa/setup`, { method: 'POST', headers });
      const d = await r.json(); if (!r.ok) throw new Error(d.message);
      setSecret(d.sharedKey); setUri(d.otpauthUri);
    } catch (e) { setMessage(e instanceof Error ? e.message : 'MFA setup failed'); }
  }
  async function submitMfa(path: 'enable' | 'disable') {
    setMessage('');
    try {
      const r = await fetch(`${API}/api/auth/mfa/${path}`, { method: 'POST', headers, body: JSON.stringify({ code }) });
      const d = await r.json(); if (!r.ok) throw new Error(d.message ?? 'Invalid code');
      setMfaEnabled(path === 'enable'); setSecret(''); setUri(''); setCode('');
      setMessage(fa ? 'تنظیمات احراز هویت به‌روزرسانی شد.' : 'Multi-factor settings updated.');
    } catch (e) { setMessage(e instanceof Error ? e.message : 'Request failed'); }
  }
  async function revoke(id?: string) {
    if (!window.confirm(fa ? 'آیا از ابطال نشست انتخاب‌شده مطمئن هستید؟' : 'Revoke the selected session?')) return;
    const r = await fetch(`${API}/api/account/sessions${id ? `/${id}` : ''}`, { method: 'DELETE', headers });
    if (r.ok) await load();
  }
  return <section className="identity-center" dir={fa ? 'rtl' : 'ltr'}>
    <header className="identity-heading"><div><span>{fa ? 'امنیت حساب کاربری' : 'ACCOUNT PROTECTION'}</span><h1>{fa ? 'هویت و دسترسی' : 'Identity & Access Security'}</h1><p>{fa ? 'نشست‌های فعال و احراز هویت چندمرحله‌ای را مدیریت کنید.' : 'Manage active sessions and multi-factor authentication.'}</p></div><button onClick={() => void load()}><RefreshCw size={16}/>{fa ? 'بروزرسانی' : 'Refresh'}</button></header>
    {message && <div className="identity-message">{message}</div>}
    <div className="identity-grid">
      <article className="identity-card"><div className="identity-card-title"><ShieldCheck/><h2>{fa ? 'احراز هویت چندمرحله‌ای' : 'Multi-factor authentication'}</h2></div><p>{fa ? 'با اپلیکیشن Authenticator یک کد یک‌بارمصرف به ورود اضافه کنید.' : 'Add a time-based one-time code using an authenticator app.'}</p>
        {!secret && <button className="identity-primary" onClick={() => void setup()}><KeyRound size={16}/>{fa ? 'راه‌اندازی Authenticator' : 'Set up authenticator'}</button>}
        {secret && <div className="identity-secret"><b>{fa ? 'کلید راه‌اندازی' : 'Setup key'}</b><code>{secret}</code><a href={uri}>{fa ? 'بازکردن برنامه Authenticator' : 'Open authenticator app'}</a><label>{fa ? 'کد شش‌رقمی' : 'Six-digit code'}</label><input inputMode="numeric" maxLength={6} value={code} onChange={e => setCode(e.target.value)}/><button className="identity-primary" disabled={code.length < 6} onClick={() => void submitMfa('enable')}>{fa ? 'تأیید و فعال‌سازی' : 'Verify & enable'}</button></div>}
        {mfaEnabled && <div className="identity-secret"><label>{fa ? 'برای غیرفعال‌سازی کد فعلی را وارد کنید' : 'Enter current code to disable'}</label><input inputMode="numeric" maxLength={6} value={code} onChange={e => setCode(e.target.value)}/><button onClick={() => void submitMfa('disable')}>{fa ? 'غیرفعال‌سازی MFA' : 'Disable MFA'}</button></div>}
      </article>
      <article className="identity-card"><div className="identity-card-title"><Laptop/><h2>{fa ? 'نشست‌های فعال' : 'Active sessions'}</h2></div><strong className="identity-count">{sessions.length}</strong><p>{fa ? 'نشست‌های دارای توکن تمدید معتبر' : 'Sessions with a valid refresh token'}</p><button className="identity-danger" onClick={() => void revoke()} disabled={!sessions.length}><Trash2 size={16}/>{fa ? 'ابطال همه نشست‌ها' : 'Revoke all sessions'}</button></article>
    </div>
    <div className="identity-card identity-session-list"><div className="identity-card-title"><Laptop/><h2>{fa ? 'دستگاه‌ها و نشست‌ها' : 'Devices & sessions'}</h2></div>
      {busy ? <p>{fa ? 'در حال بارگذاری…' : 'Loading…'}</p> : sessions.length === 0 ? <p>{fa ? 'نشست فعالی وجود ندارد.' : 'No active sessions.'}</p> : sessions.map(x => <div className="identity-session" key={x.id}><div><b>{x.deviceName || (fa ? 'دستگاه ناشناس' : 'Unknown device')}</b><small>{x.ipAddress || 'IP —'} · {new Date(x.createdAtUtc).toLocaleString(fa ? 'fa-IR' : 'en-GB')}</small><small>{x.userAgent || ''}</small></div><button aria-label="Revoke session" onClick={() => void revoke(x.id)}><Trash2 size={16}/></button></div>)}
    </div>
  </section>;
}
