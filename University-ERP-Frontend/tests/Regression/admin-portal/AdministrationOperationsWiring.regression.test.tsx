import '@testing-library/jest-dom';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { apiClient } from '../../../libs/api-clients/apiClient';
import { fetchActiveEmployees } from '../../../apps/admin-portal/src/features/EmployeeManagement/EmployeeManagement.api';
import { fetchCampusFacilities } from '../../../apps/admin-portal/src/features/FacilityBooking/FacilityBooking.api';
import { fetchAssetInventory } from '../../../apps/admin-portal/src/features/AssetRegistry/AssetRegistry.api';
import { fetchStockItems } from '../../../apps/admin-portal/src/features/StockManagement/StockManagement.api';
import { fetchCanteenMetrics } from '../../../apps/admin-portal/src/features/CanteenOrders/CanteenOrders.api';
import { fetchRecentOrders } from '../../../apps/admin-portal/src/features/PurchaseOrders/PurchaseOrders.api';
import { fetchFleetStatus } from '../../../apps/admin-portal/src/features/FleetManagement/FleetManagement.api';
import { roleApi } from '../../../apps/admin-portal/src/features/RoleAdministration/RoleAdministration.api';
import { libraryCatalogApi } from '../../../libs/api-clients/academic/libraryCatalogApi';
import { AppShell } from '../../../apps/admin-portal/src/shell/AppShell';

vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({
    identity: { id: 'admin-1', name: 'Enterprise Admin', role: 'Admin' },
    logout: vi.fn(),
  }),
}));

describe('Administration Operations Live Wiring - Regression', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('calls live relative backend routes for all 9 Administration modules and RoleAdministration', async () => {
    const getSpy = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: [] } as any);
    const postSpy = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { status: 'ok' } } as any);

    await fetchActiveEmployees();
    await fetchCampusFacilities();
    await fetchAssetInventory();
    await fetchStockItems();
    await fetchCanteenMetrics();
    await fetchRecentOrders();
    await fetchFleetStatus();
    await roleApi.getRoles();
    await libraryCatalogApi.getCatalog();
    await libraryCatalogApi.returnItem('item-123');

    expect(getSpy).toHaveBeenCalledWith('/hr/employees');
    expect(getSpy).toHaveBeenCalledWith('/facilities/reservations');
    expect(getSpy).toHaveBeenCalledWith('/assets');
    expect(getSpy).toHaveBeenCalledWith('/inventory/stock');
    expect(getSpy).toHaveBeenCalledWith('/canteen/metrics');
    expect(getSpy).toHaveBeenCalledWith('/procurement/orders');
    expect(getSpy).toHaveBeenCalledWith('/transport/status');
    expect(getSpy).toHaveBeenCalledWith('/platform/identity/admin/roles');
    expect(getSpy).toHaveBeenCalledWith('/library/catalog');
    expect(postSpy).toHaveBeenCalledWith('/library/catalog/item-123/return');
  });

  it('renders AppShell sidebar navigation links for all 21 routed admin-portal pages', () => {
    render(
      <MemoryRouter initialEntries={['/dashboard']}>
        <AppShell />
      </MemoryRouter>
    );

    const expectedPaths = [
      '/dashboard', '/reports', '/monitoring',
      '/users', '/roles', '/identity',
      '/organization', '/academic-config',
      '/workflows', '/integration', '/system', '/audit',
      '/employees', '/assets', '/facility', '/stock', '/purchase-orders', '/fleet', '/canteen',
      '/admissions-processing', '/registrar-workspace',
    ];

    const links = screen.getAllByRole('link').map((el) => el.getAttribute('href'));
    for (const path of expectedPaths) {
      expect(links).toContain(path);
    }
  });
});
