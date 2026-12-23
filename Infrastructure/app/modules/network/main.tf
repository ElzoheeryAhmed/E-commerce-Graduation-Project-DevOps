resource "aws_vpc" "vpc" {
  cidr_block           = var.vpc_cidr
  enable_dns_hostnames = true
  enable_dns_support   = true

  tags = { Name = "${var.project_name}-vpc" }
}


# ALB Nodes Subnets
resource "aws_subnet" "public" {
  for_each = { for i, az in local.azs : az => i }

  vpc_id                  = aws_vpc.vpc.id
  availability_zone       = each.key
  cidr_block              = cidrsubnet(aws_vpc.vpc.cidr_block, 8, each.value)
  map_public_ip_on_launch = true


  tags = { Name = "${var.project_name}-public-subnet-${each.key}" }
}

# App Private Subnets
resource "aws_subnet" "application" {
  for_each = { for i, az in local.azs : az => i }

  vpc_id                  = aws_vpc.vpc.id
  availability_zone       = each.key
  cidr_block              = cidrsubnet(aws_vpc.vpc.cidr_block, 8, each.value + 10)
  map_public_ip_on_launch = false


  tags = { Name = "${var.project_name}-private_app-subnet-${each.key}" }
}

# Database Private Subnets
resource "aws_subnet" "database" {
  for_each = { for i, az in local.azs : az => i }

  vpc_id                  = aws_vpc.vpc.id
  availability_zone       = each.key
  cidr_block              = cidrsubnet(aws_vpc.vpc.cidr_block, 8, each.value + 20)
  map_public_ip_on_launch = false


  tags = { Name = "${var.project_name}-private_database-subnet-${each.key}" }

}

#Database subnet group
resource "aws_db_subnet_group" "database" {
  name       = lower("${var.project_name}-db-subnetgroup")
  subnet_ids = [for s in aws_subnet.database : s.id]


  tags = { Name = "${var.project_name}-database-subnetgroup" }

}


########## Route tables ##########

# Database Private Routetable
resource "aws_route_table" "database" {
  vpc_id = aws_vpc.vpc.id

  tags = { Name = "${var.project_name}-database-routetable" }

}


# Application Private Routetable
resource "aws_route_table" "application" {
  vpc_id = aws_vpc.vpc.id


  tags = { Name = "${var.project_name}-application-routetable" }

}

# Public Routetable
resource "aws_route_table" "public" {
  vpc_id = aws_vpc.vpc.id

  route {
    cidr_block = "0.0.0.0/0"
    gateway_id = aws_internet_gateway.igw.id
  }


  tags = { Name = "${var.project_name}-public-routetable" }

}

########## Routetable To Subnet Association ##########
resource "aws_route_table_association" "public" {
  for_each       = aws_subnet.public
  subnet_id      = each.value.id
  route_table_id = aws_route_table.public.id
}

resource "aws_route_table_association" "application" {
  for_each       = aws_subnet.application
  subnet_id      = each.value.id
  route_table_id = aws_route_table.application.id
}

resource "aws_route_table_association" "database" {
  for_each       = aws_subnet.database
  subnet_id      = each.value.id
  route_table_id = aws_route_table.database.id
}


########## Endpoints ##########

# Internet Gate way
resource "aws_internet_gateway" "igw" {
  vpc_id = aws_vpc.vpc.id

  tags = { Name = "${var.project_name}-igw-internet-Gateway" }

}

# ECR Interface Endpoint
resource "aws_vpc_endpoint" "services_interface" {
  for_each            = var.services_endpoint
  vpc_id              = aws_vpc.vpc.id
  service_name        = "com.amazonaws.${var.region}.${each.value}"
  vpc_endpoint_type   = "Interface"
  subnet_ids          = [for s in aws_subnet.application : s.id]
  security_group_ids  = [aws_security_group.endpoints.id]
  private_dns_enabled = true

  tags = { Name = "${var.project_name}-${each.value}-endpoint" }
}

# S3 Gateway Endpoint
resource "aws_vpc_endpoint" "s3" {
  vpc_id            = aws_vpc.vpc.id
  service_name      = "com.amazonaws.${var.region}.s3"
  vpc_endpoint_type = "Gateway"
  route_table_ids   = [aws_route_table.application.id] #It will adjust routetable of Application subnet

  tags = { Name = "${var.project_name}-s3-endpoint" }
}


########## Security Groups ##########

resource "aws_security_group" "endpoints" {
  name   = "${var.project_name}-endpoints-sg"
  vpc_id = aws_vpc.vpc.id

  ingress {
    from_port       = 443
    to_port         = 443
    protocol        = "tcp"
    security_groups = [aws_security_group.application.id]
  }
}

# Security group for LoadBalancer Nodes
resource "aws_security_group" "alb" {
  name   = "${var.project_name}-alb-sg"
  vpc_id = aws_vpc.vpc.id

  dynamic "ingress" {
    for_each = var.alb_listen_ports
    content {
      from_port   = ingress.value
      to_port     = ingress.value
      protocol    = "tcp"
      cidr_blocks = ["0.0.0.0/0"]
    }
  }

  dynamic "egress" {
    for_each = var.container_ports
    content {
      from_port       = egress.value
      to_port         = egress.value
      protocol        = "tcp"
      security_groups = [aws_security_group.application.id]
    }
  }
}

resource "aws_security_group" "application" {
  name   = "${var.project_name}-application-sg"
  vpc_id = aws_vpc.vpc.id
}

resource "aws_security_group" "database" {
  name   = "${var.project_name}-database-sg"
  vpc_id = aws_vpc.vpc.id
}


# ALB -> app
resource "aws_vpc_security_group_ingress_rule" "app_from_alb" {
  for_each = toset([for p in var.container_ports : tostring(p)])

  security_group_id            = aws_security_group.application.id
  referenced_security_group_id = aws_security_group.alb.id
  ip_protocol                  = "tcp"
  from_port                    = tonumber(each.value)
  to_port                      = tonumber(each.value)
}

# app -> database
resource "aws_vpc_security_group_egress_rule" "app_to_db" {
  security_group_id            = aws_security_group.application.id
  referenced_security_group_id = aws_security_group.database.id
  ip_protocol                  = "tcp"
  from_port                    = var.db_port
  to_port                      = var.db_port
}

resource "aws_vpc_security_group_ingress_rule" "db_from_app" {
  security_group_id            = aws_security_group.database.id
  referenced_security_group_id = aws_security_group.application.id
  ip_protocol                  = "tcp"
  from_port                    = var.db_port
  to_port                      = var.db_port
}

# app -> interface endpoints
resource "aws_vpc_security_group_egress_rule" "app_to_endpoints" {
  security_group_id            = aws_security_group.application.id
  referenced_security_group_id = aws_security_group.endpoints.id
  ip_protocol                  = "tcp"
  from_port                    = 443
  to_port                      = 443
}


# app -> S3
resource "aws_vpc_security_group_egress_rule" "app_to_s3" {
  security_group_id = aws_security_group.application.id
  prefix_list_id    = aws_vpc_endpoint.s3.prefix_list_id
  ip_protocol       = "tcp"
  from_port         = 443
  to_port           = 443
}