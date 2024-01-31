import React from 'react';

const SearchResultCard = () => {
    return (
        <div className="card mb-3 mx-auto searchcard text-white" style={{ maxWidth: '800px' }}>
            <div className="row no-gutters">
                <div className="col-md-4">
                    <img src="src/assets/pachacool.png" className="card-img" alt="Card image" style={{ imageRendering: 'pixelated' }} />
                </div>
                <div className="col-md-8">
                    <div className="card-body">
                        <h5 className="card-title">Title of the Card</h5>
                        <p className="card-text">
                            Description of the card. This can be much longer than the title.
                        </p>
                        <p className="card-text"><small className="card-text">Date: 00/00/0000</small></p>
                        <button href="src/assets/pachacool.png" download>
                            Download Original
                        </button>
                        <button href="src/assets/murkcool.png" download>
                            Download as PDF
                        </button>
                    </div>
                </div>
            </div>
        </div>
    );
};

export default SearchResultCard;
