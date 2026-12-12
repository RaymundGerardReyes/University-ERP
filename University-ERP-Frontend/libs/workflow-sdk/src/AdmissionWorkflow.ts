import { admissionsApi } from '@university-erp/api-clients';
import { createLogger } from '@university-erp/core-logger';

const logger = createLogger('workflow-sdk', 'AdmissionWorkflow');

export type AdmissionStage =
  | 'DocumentVerification'
  | 'InterviewCompletion'
  | 'ChairpersonRecommendation'
  | 'DeanEndorsement'
  | 'RegistrarEnrollment';

export class AdmissionWorkflow {
  static async advance(admissionId: string, stage: AdmissionStage, remarks?: string): Promise<any> {
    logger.info(`Advancing admission case ${admissionId} to stage: ${stage}`);

    try {
      switch (stage) {
        case 'DocumentVerification':
          return await admissionsApi.verifyDocumentsAndForward(admissionId);

        case 'InterviewCompletion':
          return await admissionsApi.completeInterview(admissionId, remarks || 'Interview completed');

        case 'ChairpersonRecommendation':
          return await admissionsApi.recommendApplication(admissionId, remarks || 'Recommended');

        case 'DeanEndorsement':
          return await admissionsApi.endorseApplication(admissionId);

        case 'RegistrarEnrollment':
          return await admissionsApi.activateEnrollment(admissionId);

        default:
          throw new Error(`Unknown admission workflow stage: ${stage}`);
      }
    } catch (error) {
      logger.error(`Failed to advance workflow to ${stage} for ${admissionId}`, error);
      throw error;
    }
  }
}
