import { Badge, Button, Card, PageHeader, Table } from '@university-erp/ui-kit';
import React, { useState } from 'react';
import { useFinalizeAssessment, usePendingAssessments } from './SemesterBilling.hooks';
import { SemesterAssessmentDto } from './SemesterBilling.types';
import { toSafeArray } from '../../utils/arrayUtils';

export const SemesterBillingPage: React.FC = () => {
    const currentTermId = "TERM-FALL-2026";
    const { data: rawAssessments, isLoading, isError } = usePendingAssessments(currentTermId);
    const assessments: SemesterAssessmentDto[] = toSafeArray<SemesterAssessmentDto>(rawAssessments);
    const finalizeMutation = useFinalizeAssessment();
    const [actionError, setActionError] = useState<string | null>(null);
    const [actionSuccess, setActionSuccess] = useState<string | null>(null);

    const handleFinalize = async (assessmentId: string) => {
        setActionError(null);
        setActionSuccess(null);
        try {
            const invoice = await finalizeMutation.mutateAsync(assessmentId);
            setActionSuccess(`Assessment finalized. Invoice ${invoice?.invoiceId ?? ''} (${invoice?.status ?? 'UNPAID'}) generated.`);
        } catch (err: any) {
            const message =
                err?.response?.data?.message ||
                err?.response?.data?.error ||
                err?.response?.data?.title ||
                err?.message ||
                'Failed to finalize assessment.';
            setActionError(message);
        }
    };

    return (
        <div className="fade-in">
            <PageHeader
                title="Semester Billing & Assessment"
                subtitle="Review and finalize tuition assessments for enrolled students to generate invoices."
            />

            {actionError && (
              <div
                role="alert"
                style={{
                  padding: 'var(--space-3)',
                  marginBottom: 'var(--space-4)',
                  background: 'var(--danger-bg)',
                  border: '1px solid var(--danger-border)',
                  borderRadius: 'var(--radius-md)',
                  color: 'var(--danger-text)',
                  fontSize: '0.875rem'
                }}
              >
                {actionError}
              </div>
            )}

            {actionSuccess && (
              <div
                role="status"
                style={{
                  padding: 'var(--space-3)',
                  marginBottom: 'var(--space-4)',
                  background: 'var(--success-bg)',
                  border: '1px solid var(--success-border)',
                  borderRadius: 'var(--radius-md)',
                  color: 'var(--success-text)',
                  fontSize: '0.875rem'
                }}
              >
                {actionSuccess}
              </div>
            )}

            {isLoading ? (
              <div className="skeleton" style={{ height: '400px' }} data-testid="loading-skeleton" />
            ) : isError ? (
              <Card style={{ borderColor: 'var(--danger-border)', color: 'var(--danger-text)' }}>
                Failed to load pending assessments. Please retry later.
              </Card>
            ) : (
              <Card>
                  <Table>
                      <thead>
                          <tr>
                              <th>Assessment ID</th>
                              <th>Student ID</th>
                              <th>Total Assessed</th>
                              <th>Status</th>
                              <th>Actions</th>
                          </tr>
                      </thead>
                      <tbody>
                          {assessments.length > 0 ? assessments.map((assessment) => (
                              <tr key={assessment.assessmentId}>
                                  <td><span style={{ fontFamily: 'monospace' }}>{assessment.assessmentId?.substring(0, 8) ?? 'N/A'}</span></td>
                                  <td><strong>{assessment.studentId}</strong></td>
                                  <td>${Number(assessment.totalAssessed ?? 0).toFixed(2)}</td>
                                  <td>
                                      <Badge colorScheme={assessment.status === 'FINALIZED' ? 'success' : 'warning'}>
                                          {assessment.status}
                                      </Badge>
                                  </td>
                                  <td>
                                      <Button
                                          variant="primary"
                                          size="small"
                                          disabled={assessment.status === 'FINALIZED' || finalizeMutation.isPending}
                                          onClick={() => handleFinalize(assessment.assessmentId)}
                                      >
                                          {finalizeMutation.isPending ? 'Processing...' : 'Finalize & Invoice'}
                                      </Button>
                                  </td>
                              </tr>
                          )) : (
                              <tr>
                                  <td colSpan={5} style={{ textAlign: 'center', padding: 'var(--space-4)', color: 'var(--text-muted)' }}>
                                      No pending assessments for this term.
                                  </td>
                              </tr>
                          )}
                      </tbody>
                  </Table>
              </Card>
            )}
        </div>
    );
};
