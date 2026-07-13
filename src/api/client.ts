import axios from 'axios'
import { ref } from 'vue'

export const currentLabId = ref<number>(
  parseInt(localStorage.getItem('labId') ?? '1')
)

export function setLabId(id: number) {
  currentLabId.value = id
  localStorage.setItem('labId', id.toString())
}

const api = axios.create({ baseURL: '/api' })

api.interceptors.request.use((config) => {
  config.headers['X-Lab-Id'] = String(currentLabId.value)
  return config
})

export default api
