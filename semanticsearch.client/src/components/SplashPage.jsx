import React, { useState } from 'react';
import NavBar from './NavBar';
import Button from './Button';
import SearchBar from './SearchBar';
import SearchCard from './SearchResultCard';

const SplashPage = () => {
    const [searchResults, setSearchResults] = useState([]);

    const handleSearch = (results) => {
        setSearchResults(results);
    };

    return (
        <div className="splash-page">
            <NavBar />
            <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', minHeight: '100vh' }}>
                <h1>Semantic Search</h1>
                <h2>Bachelor GR7/15</h2>
                <SearchBar onSearch={handleSearch} />
                {searchResults.map((result, index) => (
                    <SearchCard key={index} title={result.title} text={result.text} />
                ))}
            </div>
        </div>
    );
};

export default SplashPage;
