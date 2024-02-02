import React, { useState } from 'react';
import axios from 'axios';
import SearchCard from './SearchResultCard';

const SearchBar = ({ onSearch }) => {
    const [searchTerm, setSearchTerm] = useState('');
    const [searchResults, setSearchResults] = useState([]);

    const handleInputChange = (event) => {
        setSearchTerm(event.target.value);
    };

    const handleSearch = async () => {
        try {
            const response = await axios.get(`https://localhost:7001/api/Document/SearchDocuments?searchString=${searchTerm}`);

            if (response.status !== 200) {
                console.log(response.status);
                // Handle non-successful response status here
                return;
            }

            const data = response.data;

            setSearchResults(data);
            onSearch(data); // Pass the results back to the parent component
        } catch (error) {
            // Handle errors here
            console.error(error);
        }
    };

    return (
        <div>
            <input
                type="text"
                placeholder="Enter search term"
                value={searchTerm}
                onChange={handleInputChange}
            />
            <button onClick={handleSearch}>Search</button>
        </div>
    );
};

export default SearchBar;
