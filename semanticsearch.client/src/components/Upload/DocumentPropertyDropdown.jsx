import React, { useState, useEffect } from 'react';
import Select from 'react-select';
import { getDocumentProperties, searchDocumentProperties, validateDocumentProperty, createDocumentProperty } from '../../services/api';

const DocumentPropertyDropdown = () => {
    const [documentProperties, setDocumentProperties] = useState([]);
    const [selectedProperty, setSelectedProperty] = useState(null);
    const [searchQuery, setSearchQuery] = useState('');

    useEffect(() => {
        fetchDocumentProperties();
    }, []);

    const fetchDocumentProperties = async () => {
        try {
            const properties = await getDocumentProperties();
            setDocumentProperties(properties);
        } catch (error) {
            console.error('Error fetching document properties:', error);
        }
    };

    const handleSearch = async (query) => {
        setSearchQuery(query);
        try {
            const properties = await searchDocumentProperties(query);
            setDocumentProperties(properties);
        } catch (error) {
            console.error('Error searching document properties:', error);
        }
    };

    const handleSelectChange = async (selectedOption) => {
        setSelectedProperty(selectedOption);
        const isValid = await validateDocumentProperty(selectedOption);
        if (!isValid) {
            const shouldCreate = window.confirm('Property is not valid. Do you want to create it?');
            if (shouldCreate) {
                await createDocumentProperty(selectedOption);
                fetchDocumentProperties();
            } else {
                setSelectedProperty(null);
            }
        }
    };

    const colourStyles = {
        control: styles => ({
            ...styles,
            backgroundColor: '#333',
            color: '#fff',
            border: '1px solid #555',
            borderRadius: '4px',
        }),
        input: styles => ({
            ...styles,
            color: '#fff',
        }),
        option: (styles, { data, isDisabled, isFocused, isSelected }) => {
            const backgroundColor = isDisabled
                ? 'red'
                : isSelected
                    ? '#444'
                    : isFocused
                        ? '#555'
                        : '#333';
            const color = '#fff'; 
            return {
                ...styles,
                backgroundColor,
                color,
                cursor: isDisabled ? 'not-allowed' : 'default',
            };
        },
        singleValue: styles => ({
            ...styles,
            color: '#fff',
        }),
        placeholder: styles => ({
            ...styles,
            color: '#ccc',
        }),
        indicatorSeparator: styles => ({
            ...styles,
            backgroundColor: '#555',
        }),
        dropdownIndicator: styles => ({
            ...styles,
            color: '#ccc',
        }),
    };

    return (
        <Select
            options={documentProperties}
            value={selectedProperty}
            onChange={handleSelectChange}
            onInputChange={handleSearch}
            inputValue={searchQuery}
            isSearchable
            styles={colourStyles}
        />
    );
};

export default DocumentPropertyDropdown;
