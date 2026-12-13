import { facilitiesApi } from '@university-erp/api-clients';
import { FacilityBookingPayload } from '@university-erp/domain-viewmodels';

export const submitFacilityBooking = async (payload: FacilityBookingPayload) => {
    return facilitiesApi.bookFacility(payload);
};

export const fetchCampusFacilities = async () => {
    return facilitiesApi.getReservations();
};
