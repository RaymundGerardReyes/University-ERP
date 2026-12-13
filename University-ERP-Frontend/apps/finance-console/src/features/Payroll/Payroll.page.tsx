import React, { useState } from 'react';
import { Badge, Button, Card, EmptyState, FormInput, Modal, PageHeader, Table } from '@university-erp/ui-kit';
import { useGeneratePayslip, usePayrollRecords } from './Payroll.hooks';
import { GeneratePayslipPayload, PayrollRecordDto } from './Payroll.types';
import { toSafeArray } from '../../utils/arrayUtils';

export const PayrollPage: React.FC = () => {
  const [currentPeriod] = useState('Aug 2026');
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [successMessage, setSuccessMessage] = useState('');

  const [formData, setFormData] = useState<GeneratePayslipPayload>({
    employeeId: '',
    basicSalary: 0,
    allowances: 0,
    deductions: 0,
    payPeriod: 'Aug 2026'
  });

  const { data: records, isLoading } = usePayrollRecords(currentPeriod);
  const generateMutation = useGeneratePayslip();

  const handleGenerate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!formData.employeeId || formData.basicSalary <= 0) return;
    try {
      const res = await generateMutation.mutateAsync(formData);
      setSuccessMessage(`Payslip generated successfully! ID: ${res.payslipId}`);
      setIsModalOpen(false);
      setFormData({
        employeeId: '',
        basicSalary: 0,
        allowances: 0,
        deductions: 0,
        payPeriod: 'Aug 2026'
      });
    } catch {
      // error handled by mutation
    }
  };

  const calculatedNet = Number(formData.basicSalary) + Number(formData.allowances) - Number(formData.deductions);

  const safeRecords = toSafeArray<PayrollRecordDto>(records);
  const totalDisbursed = safeRecords.reduce((sum, r) => sum + Number(r.netPay || 0), 0);
  const uniqueEmployees = new Set(safeRecords.map((r) => r.employeeId)).size;

  return (
    <div className="fade-in">
      <PageHeader
        title="Faculty & Staff Payroll"
        subtitle="Manage monthly compensation, generate payslips, and review disbursement histories."
        action={
          <Button variant="primary" onClick={() => setIsModalOpen(true)}>
            Generate New Payslip
          </Button>
        }
      />

      {successMessage && (
        <Card style={{ marginBottom: 'var(--space-6)', borderColor: 'var(--success-border)', background: 'var(--success-bg)', color: 'var(--success-text)' }}>
          {successMessage}
        </Card>
      )}

      {/* KPI Cards */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))', gap: 'var(--space-4)', marginBottom: 'var(--space-6)' }}>
        <Card>
          <span style={{ fontSize: '0.85rem', color: 'var(--text-secondary)' }}>Current Pay Period</span>
          <h2 style={{ margin: 'var(--space-2) 0 0 0', color: 'var(--text-primary)' }}>{currentPeriod}</h2>
        </Card>
        <Card>
          <span style={{ fontSize: '0.85rem', color: 'var(--text-secondary)' }}>Total Payroll Disbursed</span>
          <h2 style={{ margin: 'var(--space-2) 0 0 0', color: 'var(--brand-primary)' }}>${totalDisbursed.toLocaleString()}</h2>
        </Card>
        <Card>
          <span style={{ fontSize: '0.85rem', color: 'var(--text-secondary)' }}>Active Employees</span>
          <h2 style={{ margin: 'var(--space-2) 0 0 0', color: 'var(--success-text)' }}>{uniqueEmployees}</h2>
        </Card>
      </div>

      {/* Records Table */}
      <Card>
        {isLoading ? (
          <div style={{ padding: 'var(--space-4)', color: 'var(--text-secondary)' }}>Loading payroll records...</div>
        ) : safeRecords.length === 0 ? (
          <EmptyState
            title="No Payroll Records"
            description={`No payslips have been generated for ${currentPeriod} yet.`}
          />
        ) : (
          <Table>
            <thead>
              <tr>
                <th>Payroll ID</th>
                <th>Employee ID</th>
                <th>Name</th>
                <th>Department</th>
                <th>Basic Salary</th>
                <th>Net Pay</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              {safeRecords.map((r: any) => {
                const rowId = r.payrollId ?? r.id;
                return (
                  <tr key={rowId}>
                    <td style={{ fontFamily: 'monospace', fontWeight: 600 }}>{rowId}</td>
                    <td>{r.employeeId}</td>
                    <td style={{ fontWeight: 600 }}>{r.employeeName}</td>
                    <td>{r.department}</td>
                    <td>${Number(r.basicSalary ?? 0).toLocaleString()}</td>
                    <td style={{ color: 'var(--success-text)', fontWeight: 700 }}>${Number(r.netPay ?? 0).toLocaleString()}</td>
                    <td>
                      <Badge colorScheme={r.status === 'DISBURSED' ? 'success' : 'warning'}>
                        {r.status}
                      </Badge>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </Table>
        )}
      </Card>

      {/* Generate Payslip Modal */}
      {isModalOpen && (
        <Modal isOpen={isModalOpen} onClose={() => setIsModalOpen(false)}>
          <h2 style={{ marginTop: 0, marginBottom: 'var(--space-4)' }}>Generate Employee Payslip</h2>
          <form onSubmit={handleGenerate} style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-4)' }}>
            <div>
              <label style={{ display: 'block', marginBottom: 'var(--space-1)', fontWeight: 600 }}>Employee ID (GUID / Staff ID)</label>
              <FormInput
                placeholder="e.g. EMP-FAC-001"
                value={formData.employeeId}
                onChange={(e) => setFormData({ ...formData, employeeId: e.target.value })}
                required
              />
            </div>
            <div>
              <label style={{ display: 'block', marginBottom: 'var(--space-1)', fontWeight: 600 }}>Pay Period</label>
              <FormInput
                placeholder="e.g. Aug 2026"
                value={formData.payPeriod}
                onChange={(e) => setFormData({ ...formData, payPeriod: e.target.value })}
                required
              />
            </div>
            <div>
              <label style={{ display: 'block', marginBottom: 'var(--space-1)', fontWeight: 600 }}>Basic Salary ($)</label>
              <FormInput
                type="number"
                min="1"
                step="0.01"
                value={formData.basicSalary ? String(formData.basicSalary) : ''}
                onChange={(e) => setFormData({ ...formData, basicSalary: Number(e.target.value) })}
                required
              />
            </div>
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 'var(--space-4)' }}>
              <div>
                <label style={{ display: 'block', marginBottom: 'var(--space-1)', fontWeight: 600 }}>Allowances ($)</label>
                <FormInput
                  type="number"
                  min="0"
                  step="0.01"
                  value={String(formData.allowances)}
                  onChange={(e) => setFormData({ ...formData, allowances: Number(e.target.value) })}
                />
              </div>
              <div>
                <label style={{ display: 'block', marginBottom: 'var(--space-1)', fontWeight: 600 }}>Deductions ($)</label>
                <FormInput
                  type="number"
                  min="0"
                  step="0.01"
                  value={String(formData.deductions)}
                  onChange={(e) => setFormData({ ...formData, deductions: Number(e.target.value) })}
                />
              </div>
            </div>

            <div style={{ padding: 'var(--space-4)', background: 'var(--bg-hover)', borderRadius: 'var(--radius-md)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span style={{ fontWeight: 600 }}>Calculated Net Pay:</span>
              <span style={{ fontSize: '1.25rem', fontWeight: 700, color: 'var(--success-text)' }}>
                ${calculatedNet.toFixed(2)}
              </span>
            </div>

            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 'var(--space-3)', marginTop: 'var(--space-4)' }}>
              <Button variant="outline" type="button" onClick={() => setIsModalOpen(false)}>Cancel</Button>
              <Button variant="primary" type="submit" disabled={generateMutation.isPending}>
                {generateMutation.isPending ? 'Processing...' : 'Generate Payslip'}
              </Button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  );
};
