import React, { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { searchDocuments } from '@api';
import SearchResultCard from '@modules/SearchResultCard';
import SearchBar from '@modules/SearchBar';
import Pagination from '@modules/Pagination';
import SearchDropdown from '@modules/SearchDropdown';
import loadingGif from '../../assets/loading.gif';
import { useMsal } from "@azure/msal-react";

const SearchResultPage = () => {
    const [errorMessage, setErrorMessage] = useState('');
    const [searchResults, setSearchResults] = useState([]);
    const [loading, setLoading] = useState(false);
    const [currentPage, setCurrentPage] = useState(() => {
        const params = new URLSearchParams(window.location.search);
        const pageParam = params.get('page');
        console.log(pageParam, "Page param");
        return pageParam ? parseInt(pageParam) : 1;
    });
    const [paginationDisabled, setPaginationDisabled] = useState(false);
    const location = useLocation();
    const query = new URLSearchParams(location.search).get('query');
    const [pageSize, setPageSize] = useState(10);
    const [searchCriteria, setSearchCriteria] = useState([]);
    const [lastSearch, setLastsearch] = useState(null);
    const [searchCount, setSearchCount] = useState(0);
    const { accounts, instance, inProgress } = useMsal();

    useEffect(() => {
        if (inProgress === "none") { // Check here whether a change to the msal instance is in progress
            if (query != null) {
                handleSearch(query);
            }
        }
    }, [location, inProgress]);

    if (inProgress !== "none") {
        // The authentication process is in progress
        return <div>Loading...</div>;
    }

    const handleSearch = async (searchTerm) => {
        try {
            setSearchCount(0);
            setErrorMessage("");
            setSearchResults([]);
            setLoading(true);
            setPaginationDisabled(false);

            // Call the searchDocuments function from API
            console.log("About to search with:" ,searchCriteria);
            const data = await searchDocuments(searchTerm, searchCriteria, accounts, instance, currentPage);
            setLastsearch({ searchTerm: searchTerm, searchCriteria: searchCriteria });


            if (data != null && data.documentList != null) {
                if (data.documentList.length < pageSize) {
                    setPaginationDisabled(true);
                }
                setSearchResults(data.documentList);
                setSearchCount(data.searchResultCount);
            } else {
                setPaginationDisabled(true);
                setSearchResults([]);
                setSearchCount(0);
            }
        } catch (error) {
            setErrorMessage(`Error: ${error}`);
            console.error(error);
        } finally {
            setLoading(false);
        }
    };

    const handleSearchCriteriaChange = (updatedCriteria) => {
        setSearchCriteria(prevState => {
            // Check if the updatedCriteria already exists in the array
            const index = prevState.findIndex(criteria =>
                JSON.stringify(criteria) === JSON.stringify(updatedCriteria)
            );

            // If the updatedCriteria already exists, remove it from the array
            if (index !== -1) {
                return prevState.filter((_, i) => i !== index);
            } else {
                // If the updatedCriteria does not exist, add it to the array

                // Define the keys that should be considered for uniqueness
                const uniqueKeys = ['imageDocOnly', 'textDocOnly', 'fromDate', 'toDate', 'isDepreciated'];

                // Filter out existing criteria that have the same keys as updatedCriteria
                const filteredState = prevState.filter(criteria => {
                    for (const key of uniqueKeys) {
                        if (updatedCriteria.hasOwnProperty(key) && criteria.hasOwnProperty(key)) {
                            return false; // Remove duplicates if the same key exists
                        }
                    }
                    return true; // Keep criteria that do not have the same keys
                });

                return [...filteredState, updatedCriteria];
            }
        });
    };




    const handlePageChange = async (page) => {

        try {
            // Call searchDocuments to fetch new results for the given page
            const newResults = await searchDocuments(lastSearch.searchTerm, lastSearch.searchCriteria, accounts, instance, page);
            setCurrentPage(page);

            // Update searchResults state by appending newResults
            setSearchResults(newResults.documentList);
            const url = new URL(window.location.href);
            url.searchParams.set('page', page);
            window.history.pushState({ path: url.href }, '', url.href);
        } catch (error) {
            // Handle errors here
            console.error('Error fetching search results:', error);
            setErrorMessage(`Error changing page: ${error}`);
        }
    };


    return (
        <div style={{ display: 'grid', gridTemplateColumns: '25% 1fr 25%', textAlign: 'left', paddingTop: '60px', gap: '20px' }}>
            <div style={{ gridColumn: '1', padding: '0 20px' }}>
                <SearchDropdown enabled={true} onChange={handleSearchCriteriaChange} />
            </div>
            <div style={{ gridColumn: '2', padding: '0 20px' }}>
                <h2>Search</h2>
                <SearchBar defaultSearchTerm={query} />
                <br></br>
                {!loading && (
                    <h1>{searchCount === 1 ? '1 Result' : `${searchCount}${paginationDisabled ? '' : ''} Results`} for search "{query}"</h1>
                )}
                {loading && (
                    <div>
                        <img src={loadingGif} alt="Loading..." style={{ height: '100px', width: '100px' }} />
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
                {!loading && searchResults.length > 0 && (
                    <Pagination currentPage={currentPage} onPageChange={handlePageChange} paginationDisabled={paginationDisabled} count={searchCount} pageSize={pageSize} />
                )}
            </div>
            <div style={{ gridColumn: '3', padding: '0 20px' }}>
                {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            </div>
        </div>
    );
};

export default SearchResultPage;
