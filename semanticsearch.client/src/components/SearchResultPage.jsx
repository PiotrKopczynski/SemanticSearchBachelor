import React, { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { searchDocuments } from '../services/api';
import SearchResultCard from './SearchResultCard';
import SearchBar from './SearchBar';

const SearchResultPage = () => {
    const [errorMessage, setErrorMessage] = useState('');
    const [searchResults, setSearchResults] = useState([]);
    const [loading, setLoading] = useState(false);
    const location = useLocation();
    const query = new URLSearchParams(location.search).get('query');

    useEffect(() => {
        if (query != null) {
            handleSearch(query);
        }
    }, [location]);

    const handleSearch = async (searchTerm) => {
        try {
            setErrorMessage("");
            const fromDate = new URLSearchParams(location.search).get('fromDate');
            const toDate = new URLSearchParams(location.search).get('toDate');
            setSearchResults([]);
            setLoading(true);

            // Call the searchDocuments function from API
            const data = await searchDocuments(searchTerm, fromDate, toDate);

            setSearchResults(data);
        } catch (error) {
            setErrorMessage(`Error: ${error}`);
        } finally {
            setLoading(false);
        }
    };

    return (
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            <h2>Search</h2>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <SearchBar defaultSearchTerm={query} />
            <br></br>
            <h1>{searchResults.length === 1 ? '1 Result' : `${searchResults.length} Results`} for search "{query}"</h1>
            {loading && (
                <div>
                    <img src="src/assets/loading.gif" alt="Loading..." style={{ height: '100px', width: '100px' }} />
                </div>
            )}
            {!loading && searchResults.length === 0 && <p>No results found.</p>}
            {!loading && searchResults.length > 0 && (
                <div>
                    {searchResults.map((result, index) => (
                        <SearchResultCard key={index} result={result} />
                    ))}
                </div>
            )}
        </div>
    );
};

export default SearchResultPage;
