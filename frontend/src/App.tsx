import { useState, useEffect } from 'react';
import { apiClient } from './api/client';
import type { LitterDto, LitterStatus, PagedResponse } from './types';

export default function App() {
  const [breederId, setBreederId] = useState<string>('');
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [littersData, setLittersData] = useState<PagedResponse<LitterDto> | null>(null);
  const [statusFilter, setStatusFilter] = useState<LitterStatus | ''>('');
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const fetchLitters = async (currentPage: number, currentStatus: string) => {
    setLoading(true);
    setError(null);
    try {
      const statusParam = currentStatus as LitterStatus | undefined;
      const data = await apiClient.getLitters(statusParam, currentPage, 10);
      setLittersData(data);
    } catch (err: any) {
      setError(err.message || 'Failed to fetch litters.');
    } finally {
      setLoading(false);
    }
  };

  const handleLogin = (e: React.FormEvent) => {
    e.preventDefault();
    if (!breederId.trim()) return;
    apiClient.setBreederId(breederId.trim());
    setIsAuthenticated(true);
    fetchLitters(1, statusFilter);
  };

  const handlePublish = async (litterId: string) => {
    setError(null);
    setSuccess(null);
    try {
      await apiClient.publishLitter(litterId);
      setSuccess(`Litter ${litterId} successfully published!`);
      fetchLitters(page, statusFilter); // Refresh data
    } catch (err: any) {
      setError(err.message || 'Failed to publish litter.');
    }
  };

  useEffect(() => {
    if (isAuthenticated) {
      fetchLitters(page, statusFilter);
    }
  }, [page, statusFilter]);

  if (!isAuthenticated) {
    return (
      <div className="container">
        <div className="header">
          <h1>Dog Breeder API</h1>
        </div>
        <div className="litter-card" style={{ maxWidth: '400px', margin: '4rem auto', textAlign: 'center' }}>
          <h2 style={{ marginBottom: '1.5rem' }}>Welcome Back</h2>
          <form onSubmit={handleLogin} style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
            <input
              type="text"
              placeholder="Enter your Breeder ID (GUID)"
              value={breederId}
              onChange={(e) => setBreederId(e.target.value)}
              className="input-field"
              style={{ width: '100%' }}
              required
            />
            <button type="submit" className="btn">Authenticate</button>
          </form>
        </div>
      </div>
    );
  }

  return (
    <div className="container">
      <div className="header">
        <h1>Dog Litters Dashboard</h1>
        <div className="auth-panel">
          <span style={{ fontSize: '0.9rem', color: 'var(--text-secondary)' }}>ID: {breederId.substring(0, 8)}...</span>
          <button 
            className="btn" 
            style={{ background: 'transparent', border: '1px solid var(--surface-border)' }}
            onClick={() => {
              setIsAuthenticated(false);
              setLittersData(null);
              setBreederId('');
              setError(null);
              setSuccess(null);
            }}
          >
            Log Out
          </button>
        </div>
      </div>

      {error && (
        <div className="error-message">
          <strong>Error: </strong> {error}
        </div>
      )}

      {success && (
        <div className="error-message" style={{ background: 'rgba(34, 197, 94, 0.1)', color: '#86efac', borderColor: 'rgba(34, 197, 94, 0.2)' }}>
          <strong>Success: </strong> {success}
        </div>
      )}

      <div className="filters">
        <select 
          className="select-field" 
          value={statusFilter}
          onChange={(e) => {
            setStatusFilter(e.target.value as LitterStatus | '');
            setPage(1);
          }}
        >
          <option value="">All Statuses</option>
          <option value="Draft">Draft</option>
          <option value="Submitted">Submitted</option>
          <option value="Approved">Approved</option>
          <option value="Published">Published</option>
        </select>
        
        <button className="btn" onClick={() => fetchLitters(page, statusFilter)} disabled={loading}>
          {loading ? 'Refreshing...' : 'Refresh Data'}
        </button>
      </div>

      <div className="litters-grid">
        {littersData?.items.map(litter => (
          <div key={litter.id} className="litter-card">
            <div className="litter-header">
              <span className="litter-id">{litter.id.substring(0, 18)}...</span>
              <span className={`badge status-${litter.status}`}>
                {litter.status}
              </span>
            </div>
            
            <div className="litter-footer">
              <span className="litter-date">
                {new Date(litter.createdAt).toLocaleDateString()}
              </span>
              <button 
                className="btn" 
                disabled={litter.status !== 'Approved'}
                onClick={() => handlePublish(litter.id)}
              >
                Publish
              </button>
            </div>
          </div>
        ))}

        {littersData?.items.length === 0 && (
          <div className="empty-state">
            <h3>No litters found.</h3>
            <p style={{ marginTop: '0.5rem' }}>Try changing the status filter.</p>
          </div>
        )}
      </div>

      {littersData && littersData.totalPages > 1 && (
        <div className="pagination">
          <button 
            className="btn" 
            disabled={!littersData.hasPreviousPage}
            onClick={() => setPage(p => p - 1)}
          >
            Previous
          </button>
          <span>Page {littersData.pageNumber} of {littersData.totalPages}</span>
          <button 
            className="btn" 
            disabled={!littersData.hasNextPage}
            onClick={() => setPage(p => p + 1)}
          >
            Next
          </button>
        </div>
      )}
    </div>
  );
}
