import { apiClient } from '../apiClient';

export interface PrerequisiteRuleDto {
  id: string;
  requiredCourseCode: string;
  minimumGrade: string;
  isEnforced: boolean;
}

export interface CourseDefinitionDto {
  id: string;
  code: string;
  title: string;
  units: number;
  department: string;
  status: string;
  description: string;
  prerequisites?: PrerequisiteRuleDto[];
}

export interface AcademicProgramDto {
  programId: string;
  code: string;
  name: string;
  college: string;
  totalUnits: number;
  yearsToComplete: number;
  isActive: boolean;
}

export interface CurriculumSubjectDto {
  subjectId: string;
  code: string;
  title: string;
  units: number;
  department: string;
  subjectType: string;
  isElective: boolean;
  prerequisiteCodes: string[];
}

export interface CurriculumSemesterDto {
  semester: string;
  totalUnits: number;
  subjects: CurriculumSubjectDto[];
}

export interface CurriculumYearDto {
  yearLevel: number;
  semesters: CurriculumSemesterDto[];
}

export interface ProgramCurriculumDto {
  curriculumId: string;
  programId: string;
  programCode: string;
  programName: string;
  academicYear: string;
  version: string;
  status: string;
  totalUnits: number;
  years: CurriculumYearDto[];
}

function normalizeCourseCatalog(rows: any[]): CourseDefinitionDto[] {
  return (rows ?? []).map((c: any) => ({
    id: c.id ?? c.courseId ?? c.code,
    code: c.code ?? '',
    title: c.title ?? '',
    units: Number(c.units ?? 0),
    department: c.department ?? '',
    status: c.status ?? 'Active',
    description: c.description ?? '',
    prerequisites: Array.isArray(c.prerequisites)
      ? c.prerequisites.map((p: any) => ({
          id: p.id ?? p.ruleId ?? p.requiredCourseCode,
          requiredCourseCode: p.requiredCourseCode ?? '',
          minimumGrade: p.minimumGrade ?? '',
          isEnforced: Boolean(p.isEnforced),
        }))
      : [],
  }));
}

function unwrapBooleanResult(data: any): boolean {
  if (typeof data === 'boolean') return data;
  if (data && typeof data === 'object') {
    if (typeof data.value === 'boolean') return data.value;
    if (typeof data.isSuccess === 'boolean') return data.isSuccess;
  }
  return Boolean(data);
}

export const registrarCurriculumApi = {
  getSubjectCatalog: async (): Promise<CourseDefinitionDto[]> => {
    const response = await apiClient.get<any[]>('/academic/registrar/curriculum/catalog');
    return normalizeCourseCatalog(response.data);
  },

  getCurriculum: async (): Promise<CourseDefinitionDto[]> => {
    const response = await apiClient.get<any[]>('/academic/registrar/curriculum/catalog');
    return normalizeCourseCatalog(response.data);
  },

  getAllPrograms: async (): Promise<AcademicProgramDto[]> => {
    const response = await apiClient.get<AcademicProgramDto[]>('/academic/registrar/curriculum/programs');
    return response.data;
  },

  getCurriculumByProgram: async (programCode: string): Promise<ProgramCurriculumDto> => {
    const response = await apiClient.get<ProgramCurriculumDto>(
      `/academic/registrar/curriculum/programs/${encodeURIComponent(programCode)}`
    );
    return response.data;
  },

  updateMasterData: async (
    courseId: string,
    payload: { title: string; units: number; status: string; description: string }
  ): Promise<boolean> => {
    const response = await apiClient.post(`/academic/registrar/curriculum/catalog/${courseId}`, {
      courseId,
      ...payload,
    });
    return unwrapBooleanResult(response.data);
  },

  togglePrerequisite: async (courseId: string, ruleId: string, isEnforced: boolean): Promise<boolean> => {
    const response = await apiClient.post(
      `/academic/registrar/curriculum/prerequisites/${courseId}/${ruleId}/enforcement`,
      isEnforced
    );
    return unwrapBooleanResult(response.data);
  },
};
