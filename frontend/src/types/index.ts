export type LitterStatus = 'Draft' | 'Submitted' | 'Approved' | 'Published';

export interface LitterDto {
    id: string;
    breederId: string;
    status: LitterStatus;
    createdAt: string;
}

export interface PagedResponse<T> {
    items: T[];
    pageNumber: number;
    pageSize: number;
    totalCount: number;
    totalPages: number;
    hasNextPage: boolean;
    hasPreviousPage: boolean;
}
