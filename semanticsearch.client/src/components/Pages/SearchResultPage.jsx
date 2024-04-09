import React, { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { searchDocuments } from '@api';
import SearchResultCard from '@modules/SearchResultCard';
import SearchBar from '@modules/SearchBar';
import Pagination from '@modules/Pagination';

const SearchResultPage = () => {
    const [errorMessage, setErrorMessage] = useState('');
    const [searchResults, setSearchResults] = useState([]);
    const [loading, setLoading] = useState(false);
    const [currentPage, setCurrentPage] = useState(1);
    const [paginationDisabled, setPaginationDisabled] = useState(false);
    const location = useLocation();
    const query = new URLSearchParams(location.search).get('query');
    const [pageSize, setPageSize] = useState(10);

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
            setCurrentPage(1);
            setPaginationDisabled(false);

            // Call the searchDocuments function from API
            const data = await searchDocuments(searchTerm, fromDate, toDate);

            if (data.length < pageSize) {
                setPaginationDisabled(true);
            }

            setSearchResults(data);
        } catch (error) {
            setErrorMessage(`Error: ${error}`);
        } finally {
            setLoading(false);
        }
    };

    const handlePageChange = async (page) => {

        const fromDate = new URLSearchParams(location.search).get('fromDate');
        const toDate = new URLSearchParams(location.search).get('toDate');

        try {
            // Call searchDocuments to fetch new results for the given page
            const newResults = await searchDocuments(query, fromDate, toDate, page);
            setCurrentPage(page);
            if (newResults.length < pageSize) {
                setPaginationDisabled(true);
            }

            // Update searchResults state by appending newResults
            setSearchResults(prevResults => [...prevResults, ...newResults]);
        } catch (error) {
            // Handle errors here
            console.error('Error fetching search results:', error);
            setErrorMessage(`Error changing page: ${error}`);
        }
    };


    return (
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            <h2>Search</h2>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <SearchBar defaultSearchTerm={query} />
            <br></br>
            <h1>{searchResults.length === 1 ? '1 Result' : `${searchResults.length}${paginationDisabled ? '' : '+' } Results`} for search "{query}"</h1>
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
            <Pagination pageNumber={currentPage} onPageChange={handlePageChange} paginationDisabled={paginationDisabled}  />
        </div>
    );
};

export default SearchResultPage;
