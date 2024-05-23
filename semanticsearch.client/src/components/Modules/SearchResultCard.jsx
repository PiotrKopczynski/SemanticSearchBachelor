import PropTypes from 'prop-types'; // Import PropTypes
import { useNavigate } from 'react-router-dom';
import fileicon from '../../assets/fileicon.svg';

const SearchResultCard = ({ result }) => {
    const navigate = useNavigate();

    const handleDetailsClick = () => {
        // Navigate to the item details page with the item ID as a query parameter
        navigate(`/Details?id=${encodeURIComponent(result.id)}`);
    };

    return (
        <div className="card mb-3 searchcard text-white" style={{ minHeight: '200px', maxWidth: '700px', position: 'relative' }}>
            <div className="row no-gutters">
                <div className="col-md-4 d-none d-md-block">
                    <img src={fileicon} className="card-img" alt="Card image" style={{ imageRendering: 'pixelated', maxHeight: '200px', padding: '1rem' }} />
                </div>
                <div className="col-md-8">
                    <div className="card-body">
                        <h2 className="card-title">{result.title}</h2>
                        <p className="card-text">
                            {result.initialText} ...
                        </p>
                        <br></br>
                        <br></br>
                        <button className="btn btn-primary" onClick={handleDetailsClick} style={{ position: 'absolute', bottom: '20px', right: '30px' }}>View Details</button>
                    </div>
                </div>
            </div>
        </div>
    );
};

// Add PropTypes validation
SearchResultCard.propTypes = {
    result: PropTypes.shape({
        id: PropTypes.string.isRequired,
        title: PropTypes.string.isRequired,
        initialText: PropTypes.string.isRequired,
        // You can add more PropTypes validations for other properties if needed
    }).isRequired,
};

export default SearchResultCard;
