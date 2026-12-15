import React from 'react';
import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../../react/useAuth';

export type LMSRole =
  | 'ROLE_LMS_ADMIN'
  | 'ROLE_INSTRUCTOR';

interface LMSGuardProps {
  allowedRoles: LMSRole[];
}

export const LMSGuard: React.FC<LMSGuardProps> = ({ allowedRoles }) => {
  const { user, isAuthenticated } = useAuth();

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  const rawRoles = user?.roles ?? [];
  const normalizedRoles = new Set<string>(rawRoles);
  if (normalizedRoles.has('Faculty')) {
    normalizedRoles.add('ROLE_INSTRUCTOR');
  }
  if (normalizedRoles.has('Admin')) {
    normalizedRoles.add('ROLE_LMS_ADMIN');
  }

  if (normalizedRoles.has('ROLE_STUDENT') || normalizedRoles.has('Student')) {
    return <Navigate to="/unauthorized-offline-client-required" replace />;
  }

  if (normalizedRoles.has('ROLE_LMS_ADMIN')) {
    return <Outlet />;
  }

  const hasAccess = allowedRoles.some((role) => normalizedRoles.has(role));
  if (!hasAccess) {
    return <Navigate to="/unauthorized" replace />;
  }

  return <Outlet />;
};
