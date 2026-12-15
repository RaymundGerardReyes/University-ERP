import React, { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { financePaymentSessionApi, PaymentSessionDto } from '@university-erp/api-clients';
import { AuthGuard } from '@university-erp/shell-kit';
import { Alert, Badge, Button, Card } from '@university-erp/ui-kit';
import { LocalQrCode } from './components/LocalQrCode';

const TERMINAL_STATUSES = new Set(['Paid', 'Failed', 'Expired', 'Reversed', 'Cancelled']);

function resolveSafeReturnUrl(rawUrl?: string | null): string | null {
  if (!rawUrl) return null;
  const trimmed = rawUrl.trim();
  if (trimmed.startsWith('/') && !trimmed.startsWith('//')) {
    return trimmed;
  }
  try {
    const parsed = new URL(trimmed);
    if (parsed.protocol === 'http:' || parsed.protocol === 'https:') {
      return parsed.toString();
    }
  } catch {
    return null;
  }
  return null;
}

export function PaymentGatewayContent() {
  const [searchParams] = useSearchParams();
  const sessionId = searchParams.get('sessionId');
  const queryReturnUrl = searchParams.get('returnUrl');

  const [loading, setLoading] = useState(true);
  const [session, setSession] = useState<PaymentSessionDto | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<'qr' | 'card' | 'ewallet'>('qr');
  const [qrPayload, setQrPayload] = useState<string | null>(null);
  const [qrError, setQrError] = useState<string | null>(null);

  useEffect(() => {
    if (!sessionId) return;
    let active = true;
    setQrError(null);

    financePaymentSessionApi
      .getDynamicQR(sessionId)
      .then((qrResponse) => {
        if (active) setQrPayload(qrResponse.qrPayload);
      })
      .catch((qrErr: any) => {
        if (active) {
          setQrError(qrErr?.response?.data?.message || qrErr?.message || 'Unable to generate QR payment instrument.');
        }
      });

    return () => {
      active = false;
    };
  }, [sessionId]);

  useEffect(() => {
    if (!sessionId) {
      setError('No active payment session token found. Please initiate checkout from your application portal.');
      setLoading(false);
      return;
    }

    let active = true;
    let intervalId: ReturnType<typeof setInterval> | null = null;

    const stopPolling = () => {
      if (intervalId !== null) {
        clearInterval(intervalId);
        intervalId = null;
      }
    };

    const fetchSessionState = async () => {
      try {
        const data = await financePaymentSessionApi.validateSession(sessionId);
        if (!active) return;

        setSession(data);
        setLoading(false);

        if (TERMINAL_STATUSES.has(data.status)) {
          stopPolling();
        }
      } catch (err: any) {
        if (!active) return;
        setError(err?.response?.data?.message || err?.message || 'Payment session expired or invalid.');
        setLoading(false);
        stopPolling();
      }
    };

    fetchSessionState();
    intervalId = setInterval(fetchSessionState, 3000);

    return () => {
      active = false;
      stopPolling();
    };
  }, [sessionId]);

  const handleReturnToPortal = () => {
    const safeReturnUrl = resolveSafeReturnUrl(session?.returnUrl || queryReturnUrl);
    if (safeReturnUrl) {
      window.location.assign(safeReturnUrl);
      return;
    }
    if (window.opener && !window.opener.closed) {
      window.close();
      return;
    }
    window.history.back();
  };

  if (loading) {
    return (
      <main style={containerStyle}>
        <div role="status" style={{ textAlign: 'center' }}>
          <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem' }}>Verifying payment session...</p>
        </div>
      </main>
    );
  }

  if (error || (session && ['Failed', 'Expired', 'Reversed', 'Cancelled'].includes(session.status))) {
    return (
      <main style={containerStyle}>
        <Card style={{ width: '100%', maxWidth: '500px', padding: 'var(--space-8)', textAlign: 'center' }}>
          <h2 style={{ color: 'var(--danger-text)', fontSize: '1.3rem', fontWeight: 700, marginBottom: 'var(--space-3)' }}>
            Session Issue
          </h2>
          <Alert variant="danger" style={{ marginBottom: 'var(--space-6)', textAlign: 'left' }}>
            {error || `This payment session is currently marked as ${session?.status}. It can no longer accept payments.`}
          </Alert>
          <Button variant="outline" style={{ width: '100%' }} onClick={handleReturnToPortal}>
            Return to Application Portal
          </Button>
        </Card>
      </main>
    );
  }

  if (session?.status === 'Paid') {
    return (
      <main style={containerStyle}>
        <Card style={{ width: '100%', maxWidth: '500px', padding: 'var(--space-8)', textAlign: 'center' }}>
          <h2 style={{ color: 'var(--text-bright)', fontSize: '1.5rem', fontWeight: 700, marginBottom: 'var(--space-2)' }}>
            Payment Verified!
          </h2>
          <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem', marginBottom: 'var(--space-6)' }}>
            Your payment of <strong style={{ color: 'var(--text-bright)' }}>{session.currency} {session.amount?.toLocaleString(undefined, { minimumFractionDigits: 2 })}</strong> has been confirmed by the bank.
          </p>
          <div style={{ background: 'var(--bg-elevated)', padding: 'var(--space-4)', borderRadius: 'var(--radius-md)', border: '1px solid var(--border-subtle)', textAlign: 'left', marginBottom: 'var(--space-6)' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 'var(--space-2)', fontSize: '0.8rem' }}>
              <span style={{ color: 'var(--text-muted)' }}>Session Token</span>
              <span style={{ color: 'var(--text-bright)', fontFamily: 'var(--font-mono)' }}>{session.sessionId.substring(0, 16)}...</span>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 'var(--space-2)', fontSize: '0.8rem' }}>
              <span style={{ color: 'var(--text-muted)' }}>Purpose</span>
              <span style={{ color: 'var(--text-bright)' }}>{session.purpose}</span>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.8rem' }}>
              <span style={{ color: 'var(--text-muted)' }}>Status</span>
              <span style={{ color: 'var(--success-text)', fontWeight: 600 }}>PAID & VERIFIED</span>
            </div>
          </div>
          <Button variant="primary" style={{ width: '100%' }} onClick={handleReturnToPortal}>
            Done & Return to Portal
          </Button>
        </Card>
      </main>
    );
  }

  return (
    <main style={containerStyle}>
      <div style={{ width: '100%', maxWidth: '500px' }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', width: '100%', marginBottom: 'var(--space-6)' }}>
          <div>
            <h1 style={{ margin: 0, fontSize: '1.1rem', color: 'var(--text-bright)' }}>University ERP</h1>
            <p style={{ margin: 0, fontSize: '0.75rem', color: 'var(--text-muted)' }}>Secure Decoupled Payment Gateway</p>
          </div>
          <Badge colorScheme="success">PCI DSS Framework</Badge>
        </div>

        <Card style={{ width: '100%', padding: 'var(--space-8)' }}>
          <div style={{ background: 'var(--bg-elevated)', padding: 'var(--space-6)', borderRadius: 'var(--radius-md)', textAlign: 'center', border: '1px solid var(--border-subtle)', marginBottom: 'var(--space-6)' }}>
            <p style={{ margin: '0 0 var(--space-2) 0', fontSize: '0.8rem', color: 'var(--text-muted)', letterSpacing: '0.05em', textTransform: 'uppercase' }}>
              {session?.purpose}
            </p>
            <h2 style={{ margin: 0, fontSize: '2.5rem', color: 'var(--text-bright)', letterSpacing: '-0.02em' }}>
              {session?.currency} {session?.amount?.toLocaleString(undefined, { minimumFractionDigits: 2 })}
            </h2>
            <p style={{ margin: 'var(--space-4) 0 0 0', fontSize: '0.75rem', color: 'var(--text-muted)', fontFamily: 'var(--font-mono)' }}>
              Invoice: {session?.invoiceId}
            </p>
          </div>

          <div role="tablist" aria-label="Payment methods" style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 'var(--space-3)', marginBottom: 'var(--space-6)' }}>
            <Button type="button" role="tab" aria-selected={activeTab === 'qr'} variant={activeTab === 'qr' ? 'primary' : 'outline'} onClick={() => setActiveTab('qr')}>
              QR Ph
            </Button>
            <Button type="button" role="tab" aria-selected={activeTab === 'card'} variant={activeTab === 'card' ? 'primary' : 'outline'} onClick={() => setActiveTab('card')}>
              Card
            </Button>
            <Button type="button" role="tab" aria-selected={activeTab === 'ewallet'} variant={activeTab === 'ewallet' ? 'primary' : 'outline'} onClick={() => setActiveTab('ewallet')}>
              e-Wallet
            </Button>
          </div>

          {activeTab === 'qr' && (
            <div style={{ textAlign: 'center', marginBottom: 'var(--space-6)', padding: 'var(--space-4)', background: 'var(--bg-elevated)', borderRadius: 'var(--radius-md)', border: '1px solid var(--border-subtle)' }}>
              <h3 style={{ fontSize: '1rem', color: 'var(--text-bright)', marginBottom: 'var(--space-4)' }}>Scan via QR Ph / InstaPay</h3>
              {qrError ? (
                <Alert variant="danger" style={{ textAlign: 'left', marginBottom: 'var(--space-4)' }}>
                  {qrError}
                </Alert>
              ) : (
                <div style={{ width: '200px', height: '200px', margin: '0 auto var(--space-4)', background: '#fff', padding: '10px', borderRadius: '8px', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                  {qrPayload ? (
                    <LocalQrCode value={qrPayload} size={180} label="Dynamic QR Ph Code" />
                  ) : (
                    <span style={{ color: '#0f172a', fontSize: '0.8rem' }}>Loading QR Payload...</span>
                  )}
                </div>
              )}
              <p style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>Scan using any participating bank or e-wallet app.</p>
            </div>
          )}

          {activeTab === 'card' && (
            <div style={{ marginBottom: 'var(--space-6)', padding: 'var(--space-6)', background: 'var(--bg-elevated)', border: '1px dashed var(--border-subtle)', borderRadius: 'var(--radius-md)', textAlign: 'center' }}>
              <p style={{ fontSize: '0.85rem', color: 'var(--text-muted)', margin: 0 }}>
                PCI-DSS Hosted Card Component
              </p>
            </div>
          )}

          {activeTab === 'ewallet' && (
            <div style={{ textAlign: 'center', marginBottom: 'var(--space-6)', padding: 'var(--space-6)', background: 'var(--bg-elevated)', borderRadius: 'var(--radius-md)' }}>
              <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem', margin: 0 }}>
                e-Wallet checkout (GCash/Maya) redirects securely to the provider hosted page.
              </p>
            </div>
          )}
        </Card>
      </div>
    </main>
  );
}

export default function App() {
  return (
    <AuthGuard allowedRoles={['Finance', 'Admin', 'Applicant', 'Student']}>
      <PaymentGatewayContent />
    </AuthGuard>
  );
}

const containerStyle: React.CSSProperties = {
  minHeight: '100vh',
  background: 'var(--bg-base)',
  display: 'flex',
  flexDirection: 'column',
  alignItems: 'center',
  justifyContent: 'center',
  padding: 'var(--space-6)',
  fontFamily: 'var(--font-sans)',
};
