import React, { useState, useEffect } from 'react';
import { getDocumentTest, getDocument } from '../services/api';
import { useParams } from 'react-router-dom';

const DetailsPage = () => {
    const [documentData, setDocumentData] = useState(null);
    const id = new URLSearchParams(location.search).get('id');
    const [errorMessage, setErrorMessage] = useState('');

    useEffect(() => {
        const fetchDocument = async () => {
            try {
                console.log('This is the Id:', id)
                const data = await getDocument(id);
                setDocumentData(data);
            } catch (error) {
                console.error('Error fetching document:', error);
                setErrorMessage(`Failed to get document with id '${id}': ${error.message}`);
            }
        };

        fetchDocument();
    }, [id]);

    if (!documentData) {
        return (
            <div>
                <br></br>
                {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            </div>
        );
    }

    const renderTableRows = (documentData) => {
        return Object.entries(documentData).map(([key, value]) => (
            <tr key={key}>
                <td>{key}</td>
                <td>{renderValue(value)}</td>
            </tr>
        ));
    };

    const renderValue = (value) => {
        if (Array.isArray(value)) {
            return value.join(', ');
        } else if (typeof value === 'object') {
            return Object.entries(value).map(([k, v]) => (
                <div key={k}>
                    <strong>{k}:</strong> {Array.isArray(v) ? v.join(', ') : v}
                </div>
            ));
        } else {
            return value;
        }
    };

    return (
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            {documentData && <h1>{documentData.documentProperties.title}</h1>}
            <table className="details-table">
                <tbody>
                    {documentData &&
                        Object.entries(documentData).map(([section, data]) => (
                            <React.Fragment key={section}>
                                <tr>
                                    <th colSpan="2">{section}</th>
                                </tr>
                                {renderTableRows(data)}
                            </React.Fragment>
                        ))}
                </tbody>
            </table>
        </div>
    );
};

export default DetailsPage;