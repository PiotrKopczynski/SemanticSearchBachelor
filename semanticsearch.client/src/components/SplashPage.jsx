import React from 'react';
import NavBar from './NavBar';
import Button from './Button';
import SearchBar from './SearchBar';
import SearchCard from './SearchResultCard';

const SplashPage = () => {
    const handleButtonClick = () => {
        console.log('Gotem :P');
    };
const handleSearch = (searchTerm) => {
    // Handle search with the provided searchTerm
    console.log('Search term:', searchTerm);
};

    return (
        <div>
            <NavBar />
            <div>
                <h1>Semantic Search perhaps here that could be cool</h1>
                <SearchBar onSearch={handleSearch} />
                <Button label="Click me to do nothing" onClick={handleButtonClick} />
                <Button label="Check the console doe" onClick={handleButtonClick} />
                <SearchCard></SearchCard>
            </div>
        </div>
    );
};

export default SplashPage;
