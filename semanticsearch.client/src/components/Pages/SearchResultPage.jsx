import { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { searchDocuments } from '@api';
import SearchResultCard from '@modules/SearchResultCard';
import SearchBar from '@modules/SearchBar';
import Pagination from '@modules/Pagination';
import SearchDropdown from '@modules/SearchDropdown';
import loadingGif from '../../assets/loading.gif';
import { useMsal } from "@azure/msal-react";

const SearchResultPage = () => {
    const location = useLocation();
    const [errorMessage, setErrorMessage] = useState('');
    const [searchResults, setSearchResults] = useState([]);
    const [loading, setLoading] = useState(false);
    const [currentPage, setCurrentPage] = useState(() => {
        const pageParam = new URLSearchParams(location.search).get('page');
        return pageParam ? parseInt(pageParam) : 1;
    });
    const [paginationDisabled, setPaginationDisabled] = useState(false);
    const query = new URLSearchParams(location.search).get('query');
    const pageSize = 10;
    const [searchCriteria, setSearchCriteria] = useState([]);
    const [lastSearch, setLastSearch] = useState(null);
    const [searchCount, setSearchCount] = useState(0);
    const { accounts, instance, inProgress } = useMsal();

    useEffect(() => {
        const handleSearch = async (searchTerm) => {
            try {
                setSearchCount(0);
                setErrorMessage("");
                setSearchResults([]);
                setLoading(true);
                setPaginationDisabled(false);
                // Extract and parse the 'page' parameter from the URL
                const pageParam = new URLSearchParams(location.search).get('page');
                const currentPage = pageParam ? parseInt(pageParam) : 1;

                // Set the current page
                setCurrentPage(currentPage);


                const response = await searchDocuments(searchTerm, searchCriteria, accounts, instance, currentPage);
                if (response.status !== 200) {
                    throw new Error(`Error: Received status code ${response.status}`);
                }
                const data = response.data;
                setLastSearch({ searchTerm: searchTerm, searchCriteria: searchCriteria });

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

        if (inProgress === "none" && query != null) {
            handleSearch(query);
        }
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [location, inProgress, query, accounts, instance, pageSize]); // Removed searchCriteria from the dependencies


    const handlePageChange = async (page) => {
        try {
            const response = await searchDocuments(lastSearch.searchTerm, lastSearch.searchCriteria, accounts, instance, page);

            if (response.status !== 200) {
                throw new Error(`Error: Received status code ${response.status}`);
            }
            const newResults = response.data;

            setCurrentPage(page);
            setSearchResults(newResults.documentList);
            const url = new URL(window.location.href);
            url.searchParams.set('page', page);
            window.history.pushState({ path: url.href }, '', url.href);
        } catch (error) {
            console.error('Error fetching search results:', error);
            setErrorMessage(`Error changing page: ${error}`);
        }
    };

    const handleSearchCriteriaChange = (updatedCriteria) => {
        setSearchCriteria(prevState => {
            const index = prevState.findIndex(criteria =>
                JSON.stringify(criteria) === JSON.stringify(updatedCriteria)
            );

            if (index !== -1) {
                return prevState.filter((_, i) => i !== index);
            } else {
                const uniqueKeys = ['imageDocOnly', 'textDocOnly', 'fromDate', 'toDate', 'isDepreciated'];
                const filteredState = prevState.filter(criteria => {
                    for (const key of uniqueKeys) {
                        if (Object.prototype.hasOwnProperty.call(updatedCriteria, key) && Object.prototype.hasOwnProperty.call(criteria, key)) {
                            return false;
                        }
                    }
                    return true;
                });
                return [...filteredState, updatedCriteria];
            }
        });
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
                    <h1>{searchCount === 1 ? '1 Result' : `${searchCount}${paginationDisabled ? '' : ''} Results`} for search &ldquo;{query}&rdquo;</h1>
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
