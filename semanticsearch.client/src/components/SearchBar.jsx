import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { searchDocuments } from '../services/api';

const SearchBar = () => {
    const [errorMessage, setErrorMessage] = useState('');
    const [searchTerm, setSearchTerm] = useState('');
    const [loading, setLoading] = useState(false);
    const navigate = useNavigate();

    const handleInputChange = (event) => {
        setSearchTerm(event.target.value);
    };

    const handleSearch = async () => {
        try {
            setErrorMessage('');
            setLoading(true);

            // Call the searchDocuments function from API
            const data = await searchDocuments(searchTerm);

            // Navigate to search results page with search term as query parameter
            navigate(`/search-results?query=${encodeURIComponent(searchTerm)}`);
        } catch (error) {
            // Handle errors here
            setErrorMessage(`Error: ${error.message}`);
            console.error(error);
        } finally {
            setLoading(false);
        }
    };

    return (
        <div>
            <input
                type="search"
                placeholder="Enter search term"
                value={searchTerm}
                onChange={handleInputChange}
            />
            <button type="search" onClick={handleSearch} disabled={loading}>
                Search
            </button>
            {loading && (
                <div>
                    <img src="src/assets/loading.gif" alt="Loading..." style={{ height: '100px', width: '100px' }} />
                </div>
            )}
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
        </div>
    );
};

export default SearchBar;