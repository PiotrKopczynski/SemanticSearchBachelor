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
        <div onClick={handleChange} style={{ backgroundColor: value ? 'rgba(0, 0, 255, 0.2)' : 'transparent', padding: '5px', borderRadius: '5px' }}>
            {type === 'input' ? (
                <input type="text" value={value} onChange={handleChange} />
            ) : type === 'checkbox' ? (
                <input type="checkbox" checked={value} onChange={handleChange} />
            ) : null}
            <label style={{ textTransform: 'capitalize', marginLeft: '5px' }}>
                {label} {type === 'checkbox' ? ' ' : null}
            </label>
        </div>
    );
};

export default CustomField;
