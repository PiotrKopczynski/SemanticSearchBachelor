import React from 'react';

const CustomField = ({ label, type, value, onChange }) => {
    const handleChange = (event) => {
        if (type === 'checkbox') {
            // For checkboxes, toggle the checked state
            onChange(!value);
        } else {
            // For other input types, update the value directly
            onChange(event.target.value);
        }
    };

    return (
        <div>
            <label>
                {label}: {type === 'checkbox' ? ' ' : null}
            </label>
            {type === 'input' ? (
                <input type="text" value={value} onChange={handleChange} />
            ) : type === 'checkbox' ? (
                <input type="checkbox" checked={value} onChange={handleChange} />
            ) : null}
        </div>
    );
};

export default CustomField;
