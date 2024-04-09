import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';

const SearchBar = ({ defaultSearchTerm }) => {
    const [errorMessage, setErrorMessage] = useState('');
    const [searchTerm, setSearchTerm] = useState(defaultSearchTerm || '');
    const [loading, setLoading] = useState(false);
    const [fromDate, setFromDate] = useState('');
    const [toDate, setToDate] = useState('');
    const navigate = useNavigate();

    const timeRanges = [
        { label: 'Any', value: ''},
        { label: 'Last hour', value: 3600000 }, // 1 hour in milliseconds
        { label: 'Last 12 hours', value: 43200000 }, // 12 hours in milliseconds
        { label: 'Last 24 hours', value: 86400000 }, // 24 hours in milliseconds
        { label: 'Last week', value: 604800000 }, // 7 days in milliseconds
        { label: 'Last month', value: 2592000000 }, // 30 days in milliseconds (approx)
        { label: 'Last year', value: 31536000000 } // 365 days in milliseconds (approx)
    ];

    const handleInputChange = (event) => {
        setSearchTerm(event.target.value);
    };

    const handleSearch = async () => {
        try {
            setErrorMessage('');
            setLoading(true);

            // Navigate to search results page with search term and date range as query parameters
            navigate(`/search-results?query=${encodeURIComponent(searchTerm)}&fromDate=${encodeURIComponent(fromDate)}&toDate=${encodeURIComponent(toDate)}`);
        } catch (error) {
            // Handle errors here
            setErrorMessage(`Error: ${error.message}`);
            console.error(error);
        } finally {
            setLoading(false);
        }
    };

    const handleTimeRangeChange = (value) => {
        if (value === '') {
            setFromDate('');
            setToDate('');
        } else {
            const currentTime = new Date().toISOString(); // Get current time in ISO format
            value = parseInt(value);
            const selectedRange = timeRanges.find(range => range.value === value);
            if (selectedRange) {
                const fromDateValue = new Date(Date.now() - value).toISOString(); // Calculate fromDate
                const toDateValue = currentTime; // toDate is current time
                setFromDate(fromDateValue.slice(0, 19) + 'Z'); // Format fromDate
                setToDate(toDateValue.slice(0, 19) + 'Z'); // Format toDate
            }
        }
    };


    return (
        <div>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <input
                type="search"
                placeholder="Enter search term"
                value={searchTerm}
                onChange={handleInputChange}
            />
            <button type="search" onClick={handleSearch} disabled={loading}>
                Search
            </button>
            <label htmlFor="timeRangeSelect">Select Time Range:</label>
            <select id="timeRangeSelect" onChange={(e) => handleTimeRangeChange(e.target.value)}>
                {timeRanges.map((range, index) => (
                    <option key={index} value={range.value}>{range.label}</option>
                ))}
            </select>
            {loading && (
                <div>
                    <img src="src/assets/loading.gif" alt="Loading..." style={{ height: '100px', width: '100px' }} />
                </div>
            )}
        </div>
    );
};

export default SearchBar;
