import { useState } from 'react';
import PropTypes from 'prop-types'; // Import PropTypes
import { useNavigate } from 'react-router-dom';
import loadingGif from '../../assets/loading.gif';

const SearchBar = ({ defaultSearchTerm }) => {
    const [errorMessage, setErrorMessage] = useState('');
    const [searchTerm, setSearchTerm] = useState(defaultSearchTerm || '');
    const [loading, setLoading] = useState(false);
    const navigate = useNavigate();

    const handleInputChange = (event) => {
        setSearchTerm(event.target.value);
    };

    const handleSearch = async () => {
        try {
            setErrorMessage('');
            setLoading(true);

            // Navigate to search results page with search term and date range as query parameters
            navigate(`/search-results?query=${encodeURIComponent(searchTerm)}&page=1`);
        } catch (error) {
            // Handle errors here
            setErrorMessage(`Error: ${error.message}`);
            console.error(error);
        } finally {
            setLoading(false);
        }
    };

    const handleKeyPress = (event) => {
        if (event.key === 'Enter') {
            handleSearch();
        }
    };

    return (
        <div style={{alignItems: 'center', justifyContent: 'center', maxWidth: '100%' }}>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <input
                type="search"
                placeholder="Enter search term"
                value={searchTerm}
                onChange={handleInputChange}
                onKeyDown={handleKeyPress}
                style={{ alignItems: 'center', justifyContent: 'center', maxWidth: '100%' }}
            />
            <button type="search" onClick={handleSearch} disabled={loading}>
                Search
            </button>
            {loading && (
                <div>
                    <img src={loadingGif} alt="Loading..." style={{ height: '100px', width: '100px' }} />
                </div>
            )}
        </div>
    );
};

// Add PropTypes validation
SearchBar.propTypes = {
    defaultSearchTerm: PropTypes.string, // Prop validation for defaultSearchTerm
};

export default SearchBar;
