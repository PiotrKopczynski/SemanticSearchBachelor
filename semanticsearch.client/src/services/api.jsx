import axios from 'axios';
import { InteractionRequiredAuthError, BrowserAuthError } from "@azure/msal-browser";

const BASE_URL = import.meta.env.VITE_APP_BASE_URL;

// Axios instance with base URL
const axiosInstance = axios.create({
    baseURL: BASE_URL,
    headers: {
        'Content-Type': 'application/json'
    }
});

// Method for getting the bearer token and attaching it to the axios request. apiCall is a function that makes the actual API call.
const apiCallWithToken = async (apiCall, account, instance) => {
    const request = {
        scopes: ["https://semanticsearch.onmicrosoft.com/semanticsearch-api/semanticsearch.ReadWrite"],
        account: account
    };

    try {
        const response = await instance.acquireTokenSilent(request).then(tokenResponse => {
            const token = tokenResponse.accessToken;

            // Set the Authorization header request
            axiosInstance.defaults.headers.common['Authorization'] = `Bearer ${token}`;

            // Make the API call
            return apiCall();
        });

        return response;
    } catch (error) {
        if (error instanceof InteractionRequiredAuthError) {
            // This error occurs when the user needs to interact with Azure AD B2C, 
            //meaning that the user's session has likely expired.
            instance.logout(); // Log the user out
        } else if (error instanceof BrowserAuthError && error.errorCode === 'no_account_error') {
            // This error occurs when no account object is provided to acquireTokenSilent
            // and no active account has been set. Redirect the user to the login.
            instance.loginRedirect();
        }
    }
};

// Error handler function
const handleError = (error) => {
    if (error.response && error.response.data) {
        console.error('API Error:', error.response.data || error.message);
        throw error.response.data;
    } else if (error.response && error.response.data && error.response.data.message) {
        console.error('API Error:', error.response.data.message || error.message);
        throw error.response.data.message;
    } else if (error.request) {
        console.error('Network Error:', error.request);
        throw 'Network Error: Unable to connect to the server';
    } else if (error.message) {
        console.error('Error:', error.message);
        throw error.message;
    } else {
        console.error('Unknown Error Occurred');
        throw 'Unknown Error Occurred';
    }
};



// Document Endpoints
export const getDocument = async (id, accounts, instance) => {
    try {
        return apiCallWithToken(async () => {
            const response = await axiosInstance.get(`/api/Document/GetDocumentMetadata?id=${id}`);
            return response.data;
        }, accounts[0], instance);
    } catch (error) {
        handleError(error)
    }
};


export const getDocumentTest = async () => {
    return {
        "documentProperties": [
            {
                "id": "9bcb2b2a-cd3e-4ef3-80d9-ee2d01b90789",
                "label": "document",
                "isTextDocument": ["False"],
                "title": ["My Document"],
                "lastUpdatedTimestamp": ["2024-03-19T10:55:49.0230521Z"],
                "creationTimestamp": ["2024-03-19T10:55:49.0230893Z"],
                "versionId": ["d1775875-a37b-491c-9c54-a257dcb7bb46"],
                "version": ["1"],
                "previousVersionId": [""],
                "nextVersionId": [""],
                "isDepreciated": ["False"],
                "depreciationDate": [""],
                "creationDate": ["03-19"]
            }
        ],
        "documentRelations": [
            {
                "label": "documentTag",
                "id": "1c984748-677b-4203-a44a-e3e7eaeaf759",
                "name": "salgskontrakt"
            },
            {
                "label": "business",
                "id": "0e399535-c640-41e3-86da-a8bf9984b24f",
                "name": "evidi"
            }
        ]
    };
};

export const getDocumentFile = async (id, accounts, instance) => {
    try {
        return apiCallWithToken(async () => {
            const response = await axiosInstance.get(`/api/Document/GetDocumentFile?id=${id}`, { responseType: 'blob' });

            // Extract the content type from the response headers
            const contentType = response.headers['content-type'];

            // Create a Blob object from the response data
            const blob = new Blob([response.data], { type: contentType });

            // Return an object containing the blob and its content type
            return { blob, contentType };
        }, accounts[0], instance);
    } catch (error) {
        handleError(error)
    }
};



export const uploadDocument = async (accounts, instance, documentFile, title, edges = []) => {
    try {
        return apiCallWithToken(async () => {
            const formData = new FormData();
            formData.append('document', documentFile);
            formData.append('uploadDocumentDTO.title', title);
            let childindex = 0;
            let parentindex = 0;

            // Append Edges
            edges.forEach((edge, index) => {
                if (edge.label.toLowerCase().includes('tag')) {
                    formData.append(`uploadDocumentDTO.childEdges[${childindex}].ChildLabel`, edge.label);
                    formData.append(`uploadDocumentDTO.childEdges[${childindex}].ChildId`, edge.value);
                    childindex = childindex + 1;
                } else {
                    formData.append(`uploadDocumentDTO.parentEdges[${parentindex}].ParentLabel`, edge.label);
                    formData.append(`uploadDocumentDTO.parentEdges[${parentindex}].ParentId`, edge.value);
                    parentindex = parentindex + 1;
                }
            });

            const response = await axiosInstance.post('/api/Document/UploadDocument', formData, {
                headers: {
                    'Content-Type': 'multipart/form-data'
                }
            });

            if (response.status === 200) {
                const uuid = response.data;
                return uuid;
            } else {
                throw new Error('Upload failed');
            }
        }, accounts[0], instance);
    } catch (error) {
        handleError(error)
    }
};

export const updateDocument = async (newTitle, newFileData, oldData, accounts, instance, edges = []) => {
    try {
        return apiCallWithToken(async () => {
            // Check if newTitle, newFileData, and edges are not set
            if (!newTitle && !newFileData && (!edges || edges.length === 0)) {
                throw new Error('No changes provided. Please provide newTitle, newFileData, or edges to update the document.');
            }

            // Check if oldData is not set
            if (!oldData) {
                throw new Error('No existing data found. Please provide oldData to update the document.');
            }

            // Check if newTitle is provided and is different from the existing title
            if (newTitle && newTitle === oldData.documentProperties.title) {
                throw new Error('New title is the same as the existing title. No changes made.');
            }


            // If newFileData is null and newTitle is set, make the API call to update the title
            if (!newFileData) {
                if (newTitle) {
                    const url = `/api/MetadataEntity/UpdateMetadataEntityProperties?id=${oldData.documentProperties.id}&label=document`;
                    const body = {
                        title: newTitle
                    };
                    response = await axiosInstance.patch(url, body);
                }
                if (edges && edges.length > 0) {
                    edges.forEach(async (edge) => {
                        await handleEdgeCreation(edge, oldData.documentProperties.id, accounts, instance);
                    });
                }
                return "Success!";
            }
            if (newFileData) {
                const formData = new FormData();
                transformData(oldData, newTitle, formData, edges);
                formData.append('document', newFileData);

                // Send the request
                console.log(formData);
                const response = await axiosInstance.patch('/api/Document/UpdateDocumentFile', formData, {
                    headers: {
                        'Content-Type': 'multipart/form-data',
                    },
                });
                return response.data;
            }
        }, accounts[0], instance);
    }catch (error) {
        handleError(error)
    }   
};

const handleEdgeCreation = async (edge, docId, accounts, instance) => {
    try {
        return apiCallWithToken(async () => {
            console.log("edge:", edge);
            const { label, value } = edge;
            const isChild = label.toLowerCase().includes('tag');
            const fromLabel = isChild ? 'document' : label;
            const fromId = isChild ? docId : value;
            const toLabel = isChild ? label : 'document';
            const toId = isChild ? value : docId;

            // Construct the URL with query parameters
            const url = `/api/MetadataEntity/CreateRelationship?fromLabel=${fromLabel}&fromId=${fromId}&toLabel=${toLabel}&toId=${toId}`;

            // Make API call to create relationship
            const createRelationshipResponse = await axiosInstance.patch(url);
            console.log("Creating relationship:", createRelationshipResponse);
        }, accounts[0], instance);
    } catch (error) {
        handleError(error);
    }
}

export const removeEdge = async (fromLabel, fromId, toLabel, toId, accounts, instance) => {
    try {
        return apiCallWithToken(async () => {
            console.log(fromLabel, fromId, toLabel, toId);
            // Construct the URL with query parameters
            const url = `/api/MetadataEntity/DeleteRelationship?label1=${fromLabel}&id1=${fromId}&label2=${toLabel}&id2=${toId}`;

            // Make API call to create relationship
            const response = await axiosInstance.patch(url);
            return response.data;
        }, accounts[0], instance);
    } catch (error) {
        handleError(error);
    }
}


const transformData = (oldData, newTitle, formData, edges) => {
    console.log("oldData:", oldData);
    const documentProperties = oldData.documentProperties;
    Object.entries(documentProperties).forEach(([key, value]) => {
        if (key === 'title' && newTitle) {
            formData.append(`updateDocumentDTO.documentProperties.${key}`, newTitle);
        } else {
            formData.append(`updateDocumentDTO.documentProperties.${key}`, value);
        }
    });
    // Append other properties of documentProperties as needed
    let childindex = 0;
    let parentindex = 0;
    // Iterate over childEdges and append them
    if (oldData.documentRelations[0].ChildEdgesProperties && oldData.documentRelations[0].ChildEdgesProperties.length > 0) {
        oldData.documentRelations[0].ChildEdgesProperties.forEach(edge => {
            formData.append(`updateDocumentDTO.childEdges[${childindex}].ChildLabel`, edge.label);
            formData.append(`updateDocumentDTO.childEdges[${childindex}].ChildId`, edge.id); 
            childindex = childindex + 1;
        });
    }

    // Iterate over parentEdges and append them
    if (oldData.documentRelations[0].ParentEdgesProperties && oldData.documentRelations[0].ParentEdgesProperties.length > 0) {
        oldData.documentRelations[0].ParentEdgesProperties.forEach(edge => {
            formData.append(`updateDocumentDTO.parentEdges[${parentindex}].ParentLabel`, edge.label);
            formData.append(`updateDocumentDTO.parentEdges[${parentindex}].ParentId`, edge.id);
            parentindex = parentindex + 1;
        });
    }

    // Now add the additional edges
    edges.forEach((edge, index) => {
        console.log(edge);
        if (edge.label.toLowerCase().includes('tag')) {
            formData.append(`updateDocumentDTO.childEdges[${childindex}].ChildLabel`, edge.label);
            formData.append(`updateDocumentDTO.childEdges[${childindex}].ChildId`, edge.value);
            childindex = childindex + 1;
        } else {
            formData.append(`updateDocumentDTO.parentEdges[${parentindex}].ParentLabel`, edge.label);
            formData.append(`updateDocumentDTO.parentEdges[${parentindex}].ParentId`, edge.value);
            parentindex = parentindex + 1;
        }
    });
};

export const deleteDocument = async (id, previousVersionId, nextVersionId, ownerId, accounts, instance) => {
    try {
        return apiCallWithToken(async () => {
            const response = await axiosInstance.delete(`/api/Document/DeleteDocumentVersion?documentId=${id}&
previousVersionId=${previousVersionId}&nextVersionId=${nextVersionId}&ownerId=${ownerId}`);
            return response;
        }, accounts[0], instance);
    } catch (error) {
        handleError(error)
    }
    
};

export const generatePDF = async (id, accounts, instance) => {
    try {
        return apiCallWithToken(async () => {
            // Make a GET request to fetch the PDF file, specifying responseType as 'blob'
            const response = await axiosInstance.get(`/api/Document/GeneratePDF?id=${id}`, {
                responseType: 'blob'
            });

            // Create a Blob from the octet-stream data received in the response
            const pdfBlob = new Blob([response.data], { type: 'application/pdf' });

            // Return the URL of the PDF file
            return pdfBlob;
        }, accounts[0], instance);
    } catch (error) {
        handleError(error)
    }
    
};

/////////////////////////////////////////////////////////////MetadataEntity Endpoints/////////////////////////////////////////////////////////////////////////////////////////////////

export const getTags = async (accounts, instance, label) => {
    try {
        return apiCallWithToken(async () => {
            const response = await axiosInstance.get(`/api/MetadataEntity/SearchMetadataEntityByName?label=${label}`);
            return response.data;
        }, accounts[0], instance);
    } catch (error) {
        handleError(error)
    }
    
};

export const getLabels = async (accounts, instance, label = '') => {
    try {
        return apiCallWithToken(async () => {
            const response = await axiosInstance.get(`/api/MetadataEntity/SearchEntityLabels`, label);
            return response.data;
        }, accounts[0], instance);
    } catch (error) {
        handleError(error)
    }
    
};

export const createMetadataEntity = async (metadata, accounts, instance) => {
    try {
        return apiCallWithToken(async () => {
            const response = await axiosInstance.post('/api/MetadataEntity/CreateMetadataEntity', metadata);
            return response.data;
        }, accounts[0], instance);
    } catch (error) {
        handleError(error)
    }
    
};

const testresponse = [
    { title: 'This is a test 1', initialText: 'This is the description of test 1', id: '1' },
    { title: 'This is a test 2', initialText: 'This is the description of test 2', id: '2' },
    { title: 'This is a test 3', initialText: 'This is the description of test 3', id: '3' },
    { title: 'This is a test 4', initialText: 'This is the description of test 4', id: '4' },
    { title: 'This is a test 5', initialText: 'This is the description of test 5', id: '5' },
];

// Search Endpoint
export const searchDocuments = async (searchString, searchCriteria, accounts, instance, pageNumber) => {

    try {
        return apiCallWithToken(async () => {
            // Construct the URL with searchString and optionally pageNumber
            let url = `/api/Document/SearchDocuments?searchString=${searchString}`;
            if (pageNumber !== undefined) {
                url += `&pageNumber=${pageNumber}`;
            }

            // Create the request body object
            const requestBody = convertSearchCriteria(searchCriteria);

            // Send the request with or without the request body
            console.log("Searched with this:", requestBody);
            const response = await axiosInstance.post(url, requestBody);

            // Check if the response status is 200
            if (response.status !== 200) {
                // Handle non-successful response status here
                throw new Error(response.status);
            }

            // Return the response data
            return response.data;
        }, accounts[0], instance);
    } catch (error) {
        handleError(error)
    }
};



const convertSearchCriteria = (criteriaArray) => {
    const requestBody = {
        relatedVertices: [],
        documentPropertyFilters: {},
        tagIds: []
    };

    console.log("converting array:", criteriaArray);
    if (!criteriaArray) {
        return undefined;
    }

    criteriaArray.forEach(criteria => {
        for (const key in criteria) {
            switch (key) {
                case 'locations':
                    const locations = Array.isArray(criteria.locations) ? criteria.locations : [criteria.locations];
                    locations.forEach(location => {
                        requestBody.relatedVertices.push({ label: 'location', id: location });
                    });
                    break;
                case 'businesses':
                    const businesses = Array.isArray(criteria.businesses) ? criteria.businesses : [criteria.businesses];
                    businesses.forEach(business => {
                        requestBody.relatedVertices.push({ label: 'business', id: business });
                    });
                    break;
                case 'documentTags':
                    const documentTags = Array.isArray(criteria.documentTags) ? criteria.documentTags : [criteria.documentTags];
                    documentTags.forEach(tag => {
                        requestBody.tagIds.push(tag);
                    });
                    break;
                case 'imageDocOnly':
                    if (requestBody.documentPropertyFilters.isTextDocument === undefined) {
                        if (criteria.imageDocOnly) { requestBody.documentPropertyFilters.isTextDocument = false }
                    } else {
                        requestBody.documentPropertyFilters.isTextDocument = undefined;
                    }
                    break;
                case 'textDocOnly':
                    if (requestBody.documentPropertyFilters.isTextDocument === undefined) {
                        if (criteria.textDocOnly) { requestBody.documentPropertyFilters.isTextDocument = true }
                    } else {
                        requestBody.documentPropertyFilters.isTextDocument = undefined;
                    }
                    break;
                case 'isDepreciated':
                    if (criteria.isDepreciated == true) {
                        requestBody.documentPropertyFilters.isDepreciated = true;
                    }
                    break;
                case 'fromDate':
                    if (criteria.fromDate !== '') {
                        requestBody.fromDate = criteria.fromDate;
                    }
                    break;
                case 'toDate':
                    if (criteria.toDate !== '') {
                        requestBody.toDate = criteria.toDate;
                    }
                    break;
                default:
                    break;
            }
        }
    });

    return requestBody;
};





