import axios from 'axios'
import { clearToken, getToken } from '@/utils/auth'

function getApiBaseUrl() {
  if (typeof window !== 'undefined' && window.document?.location?.origin) {
    return `${window.document.location.origin}/api`
  }

  return '/api'
}

const http = axios.create({
  baseURL: getApiBaseUrl(),
  timeout: 15000,
})

http.interceptors.request.use((config) => {
  const token = getToken()

  if (token) {
    config.headers = config.headers || {}
    config.headers.Authorization = `Bearer ${token}`
  }

  return config
})

http.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      clearToken()
    }

    return Promise.reject(error)
  },
)

export default http
