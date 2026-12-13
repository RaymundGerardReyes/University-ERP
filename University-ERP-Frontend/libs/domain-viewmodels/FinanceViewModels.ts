export interface GeneratePayslipPayload {
  employeeId: string;
  basicSalary: number;
  allowances: number;
  deductions: number;
  payPeriod: string;
}

export interface GeneratePayslipResponse {
  payslipId: string;
  status: string;
}

export interface IssueInvoicePayload {
  studentId: string;
  amount: number;
  description: string;
  termId?: string;
  dueDate?: string;
}

export interface IssueInvoiceResponse {
  invoiceId: string;
  status: string;
}

export interface InvoiceDto {
  invoiceId: string;
  studentId: string;
  termId: string;
  amountDue: number;
  amountPaid: number;
  dueDate: string;
  status: string;
  description: string;
  issuedOnUtc: string;
}
