import { AuthGuard } from '@university-erp/shell-kit';
import React from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AppShell } from './AppShell';

import { AcademicConfigurationPage } from '../features/AcademicConfiguration/AcademicConfiguration.page';
import { AdmissionsWorkspacePage } from '../features/AdmissionsProcessing/AdmissionsWorkspace.page';
import { AssetRegistryPage } from '../features/AssetRegistry/AssetRegistry.page';
import { AuditCompliancePage } from '../features/AuditCompliance/AuditCompliance.page';
import { CanteenOrdersPage } from '../features/CanteenOrders/CanteenOrders.page';
import { DashboardPage } from '../features/Dashboard/Dashboard.page';
import { EmployeeManagementPage } from '../features/EmployeeManagement/EmployeeManagement.page';
import { FacilityBookingPage } from '../features/FacilityBooking/FacilityBooking.page';
import { FleetManagementPage } from '../features/FleetManagement/FleetManagement.page';
import { IdentitySecurityPage } from '../features/IdentitySecurity/IdentitySecurity.page';
import { IntegrationManagementPage } from '../features/IntegrationManagement/IntegrationManagement.page';
import { OrganizationManagementPage } from '../features/OrganizationManagement/OrganizationManagement.page';
import { PlatformMonitoringPage } from '../features/PlatformMonitoring/PlatformMonitoring.page';
import { PurchaseOrdersPage } from '../features/PurchaseOrders/PurchaseOrders.page';
import { RegistrarWorkspacePage } from '../features/RegistrarWorkspace/RegistrarWorkspace.page';
import { ReportsPage } from '../features/Reports/Reports.page';
import { RoleAdministrationPage } from '../features/RoleAdministration/RoleAdministration.page';
import { StockManagementPage } from '../features/StockManagement/StockManagement.page';
import { SystemAdministrationPage } from '../features/SystemAdministration/SystemAdministration.page';
import { UserAdministrationPage } from '../features/UserAdministration/UserAdministration.page';
import { WorkflowManagementPage } from '../features/WorkflowManagement/WorkflowManagement.page';

export const Routing: React.FC = () => {
    return (
        <BrowserRouter basename={import.meta.env.BASE_URL}>
            <Routes>
                <Route element={<AuthGuard><AppShell /></AuthGuard>}>
                    <Route path="/dashboard" element={<DashboardPage />} />
                    <Route path="/purchase-orders" element={<PurchaseOrdersPage />} />
                    <Route path="/academic-config" element={<AcademicConfigurationPage />} />
                    <Route path="/admissions-processing" element={<AdmissionsWorkspacePage />} />
                    <Route path="/registrar-workspace" element={<RegistrarWorkspacePage />} />
                    <Route path="/assets" element={<AssetRegistryPage />} />
                    <Route path="/audit" element={<AuditCompliancePage />} />
                    <Route path="/canteen" element={<CanteenOrdersPage />} />
                    <Route path="/employees" element={<EmployeeManagementPage />} />
                    <Route path="/facility" element={<FacilityBookingPage />} />
                    <Route path="/fleet" element={<FleetManagementPage />} />
                    <Route path="/identity" element={<IdentitySecurityPage />} />
                    <Route path="/integration" element={<IntegrationManagementPage />} />
                    <Route path="/organization" element={<OrganizationManagementPage />} />
                    <Route path="/reports" element={<ReportsPage />} />
                    <Route path="/roles" element={<RoleAdministrationPage />} />
                    <Route path="/monitoring" element={<PlatformMonitoringPage />} />
                    <Route path="/stock" element={<StockManagementPage />} />
                    <Route path="/system" element={<SystemAdministrationPage />} />
                    <Route path="/users" element={<UserAdministrationPage />} />
                    <Route path="/workflows" element={<WorkflowManagementPage />} />
                    <Route path="/" element={<Navigate to="/dashboard" replace />} />
                </Route>
            </Routes>
        </BrowserRouter>
    );
};
