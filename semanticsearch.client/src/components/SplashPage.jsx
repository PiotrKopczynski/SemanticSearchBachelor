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
        <div>
            <NavBar />
            <div>
                <h1>Semantic Search perhaps here that could be cool</h1>
                <SearchBar onSearch={handleSearch} />
                <Button label="Click me to do nothing" onClick={() => console.log('Gotem :P')} />
                <Button label="Check the console doe" onClick={() => console.log('Check the console doe')} />
                {searchResults.map((result, index) => (
                    <SearchCard key={index} title={result.title} text={result.text} />
                ))}
            </div>
        </div>
    );
};

export default SplashPage;
