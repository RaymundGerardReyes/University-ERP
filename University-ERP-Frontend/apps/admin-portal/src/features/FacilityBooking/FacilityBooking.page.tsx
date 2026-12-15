import { Badge, Button, Card, PageHeader } from '@university-erp/ui-kit';
import React from 'react';
import { useBookFacility, useCampusFacilities } from './FacilityBooking.hooks';

const formatSlot = (start: string, end: string): string => {
    const s = new Date(start);
    const e = new Date(end);
    if (Number.isNaN(s.getTime()) || Number.isNaN(e.getTime())) {
        return `${start} - ${end}`;
    }
    return `${s.toLocaleString()} - ${e.toLocaleTimeString()}`;
};

export const FacilityBookingPage: React.FC = () => {
    const { data: facilities, isLoading } = useCampusFacilities();
    const { mutateAsync: bookFacility, isPending } = useBookFacility();

    const handleBooking = async (roomName: string) => {
        await bookFacility({
            roomName,
            reservedBy: 'ADMIN-OVERRIDE',
            startTime: new Date().toISOString(),
            endTime: new Date(Date.now() + 7200000).toISOString()
        });
    };

    if (isLoading) return <div className="skeleton" style={{ height: '60vh', borderRadius: 'var(--radius-lg)' }} />;

    const items = facilities ?? [];
    const availableCount = items.filter((f) => f.status === 'Available').length;
    const inUseCount = items.filter((f) => f.status === 'In Use' || f.status === 'Confirmed' || f.status === 'Reserved').length;
    const maintenanceCount = items.filter((f) => f.status === 'Maintenance' || f.status === 'Cancelled').length;

    return (
        <div className="fade-in">
            <PageHeader
                title="Facility Bookings"
                subtitle="Manage and override campus space reservations."
            />

            <div className="grid-stats fade-in-delay-1" style={{ marginBottom: 'var(--space-6)' }}>
                <Card className="stat-card">
                    <div className="card-accent-top" style={{ background: 'var(--success-text)' }} />
                    <span className="stat-label">Available Spaces</span>
                    <span className="stat-value" style={{ color: 'var(--success-text)' }}>{availableCount}</span>
                    <span className="stat-trend">Ready for booking</span>
                </Card>
                <Card className="stat-card">
                    <div className="card-accent-top" style={{ background: 'var(--warning-text)' }} />
                    <span className="stat-label">Currently In Use</span>
                    <span className="stat-value" style={{ color: 'var(--warning-text)' }}>{inUseCount}</span>
                    <span className="stat-trend">Active reservations</span>
                </Card>
                <Card className="stat-card">
                    <div className="card-accent-top" style={{ background: 'var(--danger-text)' }} />
                    <span className="stat-label">Unavailable / Maintenance</span>
                    <span className="stat-value" style={{ color: 'var(--danger-text)' }}>{maintenanceCount}</span>
                    <span className="stat-trend">Out of commission</span>
                </Card>
            </div>

            <div className="grid-auto fade-in-delay-2">
                {items.map((fac) => {
                    let badgeColor: 'success' | 'warning' | 'danger' = 'success';
                    if (fac.status === 'In Use' || fac.status === 'Confirmed' || fac.status === 'Reserved') badgeColor = 'warning';
                    if (fac.status === 'Maintenance' || fac.status === 'Cancelled') badgeColor = 'danger';

                    return (
                        <Card key={fac.id} style={{ display: 'flex', flexDirection: 'column' }}>
                            <div className="card-accent-top" style={{ background: `var(--${badgeColor}-text)` }} />

                            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', marginBottom: 'var(--space-4)' }}>
                                <span style={{ fontSize: '0.75rem', color: 'var(--text-muted)', fontFamily: "'JetBrains Mono', monospace" }}>{fac.id}</span>
                                <Badge colorScheme={badgeColor}>{fac.status}</Badge>
                            </div>

                            <h3 style={{ color: 'var(--text-bright)', margin: '0 0 var(--space-1) 0', fontSize: '1.15rem' }}>{fac.roomName}</h3>
                            <p style={{ color: 'var(--brand-primary)', margin: '0 0 var(--space-4) 0', fontSize: '0.85rem', fontWeight: 600 }}>Reserved by: {fac.reservedBy}</p>

                            <div style={{ background: 'var(--bg-elevated)', padding: 'var(--space-3)', borderRadius: 'var(--radius-md)', border: '1px solid var(--border-subtle)', marginBottom: 'var(--space-6)' }}>
                                <div className="data-row" style={{ padding: 0, borderBottom: 'none' }}>
                                    <span className="data-label">Schedule</span>
                                    <span className="data-value">{formatSlot(fac.startTime, fac.endTime)}</span>
                                </div>
                            </div>

                            <div style={{ marginTop: 'auto' }}>
                                <Button
                                    variant={fac.status === 'Available' ? 'primary' : 'secondary'}
                                    disabled={fac.status !== 'Available' || isPending}
                                    onClick={() => handleBooking(fac.roomName)}
                                    style={{ width: '100%' }}
                                >
                                    {fac.status === 'Available' ? 'Force Reservation' : 'Unavailable'}
                                </Button>
                            </div>
                        </Card>
                    );
                })}
            </div>
        </div>
    );
};
