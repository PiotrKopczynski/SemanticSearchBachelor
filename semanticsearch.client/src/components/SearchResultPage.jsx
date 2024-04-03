import React, { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { searchDocuments } from '../services/api';
import SearchResultCard from './SearchResultCard';
import SearchBar from './SearchBar';

const SearchResultPage = () => {
    const [searchResults, setSearchResults] = useState([]);
    const [loading, setLoading] = useState(false);
    const location = useLocation();
    const query = new URLSearchParams(location.search).get('query');

    useEffect(() => {
        if (query != null) {
            handleSearch(query);
        }
    }, [query]);

    const handleSearch = async (searchTerm) => {
        try {
            setLoading(true);

            // Call the searchDocuments function from API
            const data = await searchDocuments(searchTerm);

            setSearchResults(data);
        } catch (error) {
            // Handle errors here
            console.error(error);
        } finally {
            setLoading(false);
        }
    };

    return (
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            <h2>Search</h2>
            <SearchBar />
            <br></br>
            <h1>{searchResults.length === 1 ? '1 Result' : `${searchResults.length} Results`} for search "{query}"</h1>
            {loading && <p>Searching...</p>}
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
