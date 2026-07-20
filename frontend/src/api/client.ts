import type { LitterDto, PagedResponse } from '../types';
import type { LitterStatus } from '../types';

const API_BASE = import.meta.env.DEV ? 'http://localhost:5030/api' : '/api';

export class ApiClient {
    private breederId: string | null = null;

    setBreederId(id: string) {
        this.breederId = id;
    }

    private getHeaders(): HeadersInit {
        const headers: HeadersInit = {
            'Content-Type': 'application/json',
        };
        if (this.breederId) {
            headers['X-Breeder-Id'] = this.breederId;
        }
        return headers;
    }

    async getLitters(status?: LitterStatus, pageNumber = 1, pageSize = 10): Promise<PagedResponse<LitterDto>> {
        const url = new URL(`${API_BASE}/litters`, window.location.origin);
        url.searchParams.append('pageNumber', pageNumber.toString());
        url.searchParams.append('pageSize', pageSize.toString());
        if (status) {
            url.searchParams.append('status', status);
        }

        const response = await fetch(url.toString(), {
            method: 'GET',
            headers: this.getHeaders(),
        });

        if (!response.ok) {
            const errorText = await response.text();
            throw new Error(`Failed to fetch litters: ${errorText}`);
        }

        return response.json();
    }

    async publishLitter(litterId: string): Promise<LitterDto> {
        const response = await fetch(`${API_BASE}/litters/${litterId}/publish`, {
            method: 'POST',
            headers: this.getHeaders(),
        });

        if (!response.ok) {
            const error = await response.json().catch(() => ({}));
            throw new Error(error.title || error.message || 'Failed to publish litter.');
        }

        return response.json();
    }
}

export const apiClient = new ApiClient();
