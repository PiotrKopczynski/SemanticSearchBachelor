import React, { useState } from 'react';
import axios from 'axios';

const SearchBar = ({ onSearch }) => {
    const [searchTerm, setSearchTerm] = useState('');
    const [loading, setLoading] = useState(false);

    const handleInputChange = (event) => {
        setSearchTerm(event.target.value);
    };

    const handleSearch = async () => {
        try {
            setLoading(true);

            const response = await axios.get(`https://localhost:7001/api/Document/SearchDocuments?searchString=${searchTerm}`);

            if (response.status !== 200) {
                console.log(response.status);
                // Handle non-successful response status here
                return;
            }

            const data = response.data;

            onSearch(data); // Pass the results back to the parent component
        } catch (error) {
            // Handle errors here
            console.error(error);
        } finally {
            setLoading(false);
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
            <button onClick={handleSearch} disabled={loading}>
                Search
            </button>
            {loading && (
                <div>
                    <img src="src/assets/loading.gif" alt="Loading..." style={{ height: '100px', width: '100px' }} />
                </div>
            )}
        </div>
    );
};

export default SearchBar;
