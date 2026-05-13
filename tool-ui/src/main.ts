import { createApp } from 'vue'
import './style.css'
import App from './App.vue'
import antd from 'antdv-next'
import 'antdv-next/dist/reset.css'
import router from './router'

const app = createApp(App)
app.use(antd)
app.use(router)
app.mount('#app')
