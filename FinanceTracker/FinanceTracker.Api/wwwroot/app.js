'use strict';
const today = () => { const d = new Date(); return `${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}-${String(d.getDate()).padStart(2,'0')}`; };
const newCategory = () => ({name:'', monthlyBudget:0, isActive:true});
const newItem = () => ({name:'',categoryId:'',isActive:true});
const newTransaction = () => ({date:today(),amount:'',comment:'',expenseItemId:''});
Vue.createApp({
 data:()=>({tabs:[{id:'budget',label:'Бюджет'},{id:'categories',label:'Категории'},{id:'items',label:'Статьи расходов'},{id:'transactions',label:'Транзакции'}],tab:'budget',categories:[],items:[],transactions:[],budget:null,daySummary:null,category:newCategory(),item:newItem(),transaction:newTransaction(),period:'all',filterDay:today(),filterMonth:today().slice(0,7),budgetMonth:today().slice(0,7),busy:false,error:'',message:'',requestNo:0,budgetNo:0}),
 computed:{locked(){return Boolean(this.transaction.id && this.items.find(i=>i.id===this.transaction.expenseItemId)?.isActive===false);},selectableItems(){return this.items.filter(i=>i.isActive || (this.locked && i.id===this.transaction.expenseItemId));},total(){return this.transactions.reduce((a,t)=>a+Math.round(t.amount*100),0)/100;}},
 methods:{
  money(n){return new Intl.NumberFormat('ru-RU',{style:'currency',currency:'RUB'}).format(n);}, percent(r){return r.budget===0?(r.spent>0?100:0):Math.min(100,r.spent/r.budget*100);},
  async api(path,method='GET',body){const res=await fetch('/api/'+path,{method,headers:body?{'Content-Type':'application/json'}:{},body:body?JSON.stringify(body):undefined});if(!res.ok){let p;try{p=await res.json();}catch{} throw new Error(p?.detail || (p?.errors?Object.values(p.errors).flat().join(' '):null)||p?.title||`HTTP ${res.status}`);}return res.status===204?null:res.json();},
  async loadReference(){[this.categories,this.items]=await Promise.all([this.api('categories'),this.api('expense-items')]);},
  async loadBudget(){const id=++this.budgetNo;if(!this.budgetMonth){this.budget=null;return;}try{const result=await this.api('categories/budget?month='+encodeURIComponent(this.budgetMonth));if(id===this.budgetNo)this.budget=result;}catch(e){this.error=e.message;}},
  async loadTransactions(){const id=++this.requestNo;const p=this.period;const day=this.filterDay;const month=this.filterMonth;this.daySummary=null;if((p==='day'&&!day)||(p==='month'&&!month)){this.transactions=[];return;}const q=p==='day'?'?date='+encodeURIComponent(day):p==='month'?'?month='+encodeURIComponent(month):'';try{const [rows,summary]=await Promise.all([this.api('transactions'+q),p==='day'?this.api('transactions/day-summary?date='+encodeURIComponent(day)):null]);if(id===this.requestNo){this.transactions=rows;this.daySummary=summary;}}catch(e){this.error=e.message;}},
  async refresh(){await this.loadReference();await Promise.all([this.loadBudget(),this.loadTransactions()]);},
  async switchTab(tab){this.tab=tab;this.error='';this.message='';try{await this.refresh();}catch(e){this.error=e.message;}},
  resetCategory(){this.category=newCategory();},resetItem(){this.item=newItem();},resetTransaction(){this.transaction=newTransaction();},
  async mutate(action,reset){if(this.busy)return;this.busy=true;this.error='';this.message='';try{await action();if(reset)reset();this.message='Изменения сохранены.';await this.refresh();}catch(e){this.error=e.message;}finally{this.busy=false;}},
  saveCategory(){const {id,name,monthlyBudget,isActive}=this.category;return this.mutate(()=>this.api('categories'+(id?'/'+id:''),id?'PUT':'POST',{name,monthlyBudget,isActive}),()=>this.resetCategory());},
  saveItem(){const {id,name,categoryId,isActive}=this.item;return this.mutate(()=>this.api('expense-items'+(id?'/'+id:''),id?'PUT':'POST',{name,categoryId,isActive}),()=>this.resetItem());},
  saveTransaction(){const {id,date,amount,comment,expenseItemId}=this.transaction;return this.mutate(()=>this.api('transactions'+(id?'/'+id:''),id?'PUT':'POST',{date,amount,comment,expenseItemId}),()=>this.resetTransaction());},
  remove(type,id){if(!confirm('Удалить запись?'))return;return this.mutate(()=>this.api(type+'/'+id,'DELETE'),()=>{if(type==='categories'&&this.category.id===id)this.resetCategory();if(type==='expense-items'&&this.item.id===id)this.resetItem();if(type==='transactions'&&this.transaction.id===id)this.resetTransaction();});}
 },async mounted(){try{await this.refresh();}catch(e){this.error=e.message;}}
}).mount('#app');
