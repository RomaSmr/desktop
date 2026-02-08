# urls.py

from django.urls import path
from . import views

urlpatterns = [
    path("register/", views.RegisterAPIView.as_view(), name="register"),
    path("login/", views.LoginAPIView.as_view(), name="login"),
    path("orders/create/", views.OrderCreateAPIView.as_view(), name="order-create"),
    path("orders/", views.OrderListAPIView.as_view(), name="order-list"),
    path('clients/', views.ClientListAPIView.as_view(), name='client-list'),
    path('clients/create/', views.ClientCreateAPIView.as_view(), name='client-create'),
    path('equipment/', views.EquipmentListAPIView.as_view(), name='equipment-list'),
    path('orders/export-pdf/', views.OrderExportPDFView.as_view(), name='order-export-pdf'),
    path('orders/stats/', views.OrderStatsAPIView.as_view(), name='order-stats'),
]