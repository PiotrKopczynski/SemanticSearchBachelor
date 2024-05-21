import { useState, useEffect } from 'react';
import { getLabels, createMetadataEntity } from '@api';
import { useMsal } from "@azure/msal-react";

const CreateMetadataEntity = () => {
    const [errorMessage, setErrorMessage] = useState('');
    const [labels, setLabels] = useState([]);
    const [selectedLabel, setSelectedLabel] = useState('');
    const [entityName, setEntityName] = useState('');
    const { accounts, instance } = useMsal();

    useEffect(() => {
        const fetchLabels = async () => {
            try {
                const labelsData = await getLabels(accounts, instance);
                setLabels(labelsData);
            } catch (error) {
                setErrorMessage(`Error fetching labels: ${error.message}`);
                console.error('Error fetching labels:', error);
            }
        };

        fetchLabels();
    }, [accounts, instance]);

    const handleLabelChange = (e) => {
        setSelectedLabel(e.target.value);
    };

    const handleEntityNameChange = (e) => {
        setEntityName(e.target.value);
    };

    const handleSubmit = async () => {
        if (!selectedLabel || !entityName) {
            console.error('Label and Entity Name are required');
            return;
        }

        try {
            setErrorMessage('');
            const response = await createMetadataEntity({ entityLabel: selectedLabel, entityName: entityName }, accounts, instance);
            console.log('Metadata entity created:', response);
            // Reset form after successful submission
            setSelectedLabel('');
            setEntityName('');
        } catch (error) {
            setErrorMessage(`Error: ${error.message}`);
            console.error('Error creating metadata entity:', error);
        }
    };

    return (
        <div>
            <h2>Create Metadata Entity</h2>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <div>
                <label>Select Label:</label>
                <select value={selectedLabel} onChange={handleLabelChange}>
                    <option value="">Select a label...</option>
                    {labels.map((label, index) => (
                        <option key={index} value={label}>{label}</option>
                    ))}
                </select>
            </div>
            <div>
                <label>Enter Entity Name:</label>
                <input type="text" value={entityName} onChange={handleEntityNameChange} />
            </div>
            <button onClick={handleSubmit}>Create Entity</button>
        </div>
    );
};

export default CreateMetadataEntity;
